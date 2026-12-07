namespace Annotate.Markdown;

/// <summary>
/// Reads references, captions, citations, and cross-references from parsed blocks. It never changes a block:
/// a definitions paragraph or a caption keeps its paragraph span, so stored block ordinals stay valid.
/// </summary>
internal static class NumberingReader
{
    public static Numbering Read(string source, IReadOnlyList<Block> blocks)
    {
        Scan scan = new(source);
        scan.Containers(blocks);
        scan.Blocks(blocks);
        if (scan.Entries.Count == 0 && scan.Captions.Count == 0 && scan.Citations.Count == 0 && scan.Crosses.Count == 0)
        {
            return Numbering.Empty;
        }

        return scan.Build();
    }

    private readonly record struct Definition(string Key, int Start, int TextStart, int End);

    private sealed class Scan(string source)
    {
        public List<Definition> Entries { get; } = [];

        public List<Caption> Captions { get; } = [];

        public List<CitationInline> Citations { get; } = [];

        public List<CrossReferenceInline> Crosses { get; } = [];

        private readonly HashSet<int> _definitions = [];

        // Definitions count only at the top level. Inside a quote or details block a [^key]: line stays ordinary text,
        // so the export never has to cut a definition out of a container.
        public void Containers(IReadOnlyList<Block> blocks, bool nested = false)
        {
            for (int index = 0; index < blocks.Count; index++)
            {
                Block block = blocks[index];
                if (block is QuoteBlock quote)
                {
                    Containers(quote.Children, nested: true);
                }
                else if (block is DetailsBlock details)
                {
                    Containers(details.Children, nested: true);
                }
                else if (block is ParagraphBlock paragraph && !nested && ReadDefinitions(paragraph))
                {
                    _definitions.Add(paragraph.Start);
                }
                else if (block is ParagraphBlock caption)
                {
                    ReadCaption(blocks, index, caption);
                }
            }
        }

        private void ReadCaption(IReadOnlyList<Block> blocks, int index, ParagraphBlock paragraph)
        {
            bool figure = index > 0
                && IsFigure(blocks[index - 1])
                && AddCaption(paragraph, CaptionKind.Figure, blocks[index - 1].Start);
            if (!figure && index + 1 < blocks.Count && blocks[index + 1] is TableBlock table)
            {
                AddCaption(paragraph, CaptionKind.Table, table.Start);
            }
        }

        public void Blocks(IReadOnlyList<Block> blocks)
        {
            foreach (Block block in blocks)
            {
                switch (block)
                {
                    case HeadingBlock heading:
                        Inlines(heading.Inlines);
                        break;
                    case ParagraphBlock paragraph when !_definitions.Contains(paragraph.Start):
                        Inlines(paragraph.Inlines);
                        break;
                    case ListBlock list:
                        Items(list.Items);
                        break;
                    case TableBlock table:
                        foreach (TableCell cell in table.Header.Concat(table.Rows.SelectMany(row => row)))
                        {
                            Inlines(cell.Inlines);
                        }

                        break;
                    case QuoteBlock quote:
                        Blocks(quote.Children);
                        break;
                    case DetailsBlock details:
                        Inlines(details.Summary);
                        Blocks(details.Children);
                        break;
                }
            }
        }

        public Numbering Build()
        {
            List<string> problems = [];
            Dictionary<string, Definition> defined = new(StringComparer.Ordinal);
            foreach (Definition entry in Entries)
            {
                if (!defined.TryAdd(entry.Key, entry) && !problems.Contains(Twice(entry.Key)))
                {
                    problems.Add(Twice(entry.Key));
                }
            }

            HashSet<string> labels = new(StringComparer.Ordinal);
            foreach (Caption caption in Captions.Where(caption => caption.Key is not null))
            {
                string label = $"{{#{Prefix(caption.Kind)}:{caption.Key}}}";
                string twice = $"Label {label} is used more than once. Give each figure and table its own key.";
                if (!labels.Add(label) && !problems.Contains(twice))
                {
                    problems.Add(twice);
                }
            }

            Dictionary<string, int> numbers = new(StringComparer.Ordinal);
            // The syntax is opt-in: text like [^a-z] in a revision without any definition stays plain text.
            foreach (CitationInline citation in Citations)
            {
                if (!defined.ContainsKey(citation.Key))
                {
                    if (defined.Count == 0)
                    {
                        continue;
                    }

                    string missing = $"Reference [^{citation.Key}] has no definition. Add a paragraph line \"[^{citation.Key}]: <entry>\".";
                    if (!problems.Contains(missing))
                    {
                        problems.Add(missing);
                    }
                }
                else
                {
                    numbers.TryAdd(citation.Key, numbers.Count + 1);
                }
            }

            HashSet<string> keys = [.. Captions.Where(caption => caption.Key is not null).Select(caption => $"{Prefix(caption.Kind)}:{caption.Key}")];
            foreach (CrossReferenceInline cross in Crosses)
            {
                string key = $"{Prefix(cross.Kind)}:{cross.Key}";
                string missing = cross.Kind == CaptionKind.Figure
                    ? $"Cross-reference [@{key}] has no figure. Put \"Figure: <caption> {{#{key}}}\" right after the image or the Mermaid fence."
                    : $"Cross-reference [@{key}] has no table. Put \"Table: <title> {{#{key}}}\" right before the table.";
                if (Captions.Count > 0 && !keys.Contains(key) && !problems.Contains(missing))
                {
                    problems.Add(missing);
                }
            }

            List<ReferenceEntry> cited = [];
            List<ReferenceEntry> uncited = [];
            List<string> unused = [];
            foreach (Definition entry in defined.Values)
            {
                IReadOnlyList<Inline> inlines = BareLinks.Link(source, InlineReader.Read(source, entry.TextStart, entry.End));
                int? number = numbers.TryGetValue(entry.Key, out int found) ? found : null;
                (number is null ? uncited : cited).Add(new ReferenceEntry(entry.Key, number, entry.Start, entry.TextStart, entry.End, inlines));
                if (number is null)
                {
                    unused.Add(entry.Key);
                }
            }

            return new Numbering([.. cited.OrderBy(entry => entry.Number), .. uncited], Captions, _definitions, problems, unused);
        }

        private static string Twice(string key) =>
            $"Reference [^{key}] is defined more than once. Keep one \"[^{key}]: <entry>\" line.";

        private static string Prefix(CaptionKind kind) => kind == CaptionKind.Figure ? "fig" : "tab";

        private void Items(IReadOnlyList<ListItem> items)
        {
            foreach (ListItem item in items)
            {
                Inlines(item.Inlines);
                Items(item.Items);
            }
        }

        private void Inlines(IReadOnlyList<Inline> inlines)
        {
            foreach (Inline inline in inlines)
            {
                switch (inline)
                {
                    case CitationInline citation:
                        Citations.Add(citation);
                        break;
                    case CrossReferenceInline cross:
                        Crosses.Add(cross);
                        break;
                    case EmphasisInline emphasis:
                        Inlines(emphasis.Children);
                        break;
                    case StrikeInline strike:
                        Inlines(strike.Children);
                        break;
                    case LinkInline link:
                        Inlines(link.Children);
                        break;
                }
            }
        }

        // Every line of the paragraph that starts with [^key]: opens an entry; any other line continues the entry above.
        private bool ReadDefinitions(ParagraphBlock paragraph)
        {
            int count = Entries.Count;
            int line = paragraph.Start;
            while (line < paragraph.End)
            {
                int newline = source.IndexOf('\n', line, paragraph.End - line);
                int next = newline < 0 ? paragraph.End : newline + 1;
                int contentEnd = TrimEnd(line, newline < 0 ? paragraph.End : newline);
                int marker = SkipSpace(line, contentEnd);
                if (marker + 1 < contentEnd
                    && source[marker] == '['
                    && source[marker + 1] == '^'
                    && MarkerReader.TryKey(source, marker + 2, contentEnd, ']', out string key, out int close)
                    && close + 1 < contentEnd
                    && source[close + 1] == ':')
                {
                    Entries.Add(new Definition(key, marker, SkipSpace(close + 2, contentEnd), contentEnd));
                }
                else if (Entries.Count == count)
                {
                    return false;
                }
                else if (contentEnd > line)
                {
                    Definition last = Entries[^1];
                    Entries[^1] = last with { End = contentEnd };
                }

                line = next;
            }

            return Entries.Count > count;
        }

        private bool AddCaption(ParagraphBlock paragraph, CaptionKind kind, int targetStart)
        {
            string word = kind == CaptionKind.Figure ? "Figure:" : "Table:";
            int start = SkipSpace(paragraph.Start, paragraph.End);
            if (string.CompareOrdinal(source, start, word, 0, word.Length) != 0)
            {
                return false;
            }

            int end = TrimEnd(start, paragraph.End);
            int titleStart = SkipSpace(start + word.Length, end);
            int titleEnd = end;
            string? key = null;
            int brace = end > titleStart && source[end - 1] == '}' ? source.LastIndexOf("{#", end - 1, end - titleStart, StringComparison.Ordinal) : -1;
            if (brace >= 0
                && MarkerReader.TryKind(source, brace + 2, end, out CaptionKind labelled)
                && labelled == kind
                && MarkerReader.TryKey(source, brace + 6, end, '}', out string found, out int close)
                && close == end - 1)
            {
                key = found;
                titleEnd = TrimEnd(titleStart, brace);
            }

            int number = Captions.Count(caption => caption.Kind == kind) + 1;
            Captions.Add(new Caption(
                kind,
                number,
                key,
                paragraph.Start,
                titleStart,
                titleEnd,
                end,
                targetStart,
                InlineReader.Read(source, titleStart, titleEnd)));
            return true;
        }

        // A mermaid fence, or a paragraph that holds one image and nothing else but spaces.
        private bool IsFigure(Block block) => block switch
        {
            CodeBlock code => code.Language.Equals("mermaid", StringComparison.OrdinalIgnoreCase),
            ParagraphBlock paragraph => paragraph.Inlines.Count(inline => inline is ImageInline) == 1
                && paragraph.Inlines.All(inline => inline is ImageInline
                    || (inline is TextInline && string.IsNullOrWhiteSpace(source[inline.Start..inline.End]))),
            _ => false,
        };

        private int SkipSpace(int index, int limit)
        {
            while (index < limit && source[index] is ' ' or '\t')
            {
                index++;
            }

            return index;
        }

        private int TrimEnd(int start, int end)
        {
            while (end > start && char.IsWhiteSpace(source[end - 1]))
            {
                end--;
            }

            return end;
        }
    }
}