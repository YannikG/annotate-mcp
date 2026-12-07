namespace Annotate.E2E.Tests;

// Neutral demo content for the documentation screenshots: a made-up shop and its plans and documents.
internal static class ScreenshotDemo
{
    public const string ShopFolder = "/home/dev/acme-shop";

    public const string ApiFolder = "/home/dev/acme-api";

    public const string Wishlist = "Add a wishlist to the shop";

    public const string WishlistV1 = """
        # Goal

        Signed-in customers can save products to a wishlist and move them to the cart later.

        # Scope

        - A heart button on the product card and on the product page.
        - A Wishlist page under the account menu.
        - Move to cart, and remove.

        # Data

        Store one `wishlist_items` row per customer and product, with the date it was added.

        # Rollout

        Ship behind the `wishlist` feature flag, first to staff accounts.
        """;

    public static string WishlistV2(string image) => $$"""
        # Goal

        Signed-in customers can save products to a wishlist and move them to the cart later. Guests keep a wishlist in the browser until they sign in.

        # Scope

        - A heart button on the product card and on the product page.
        - A Wishlist page under the account menu.
        - Move to cart, and remove.

        # Design

        The heart sits on the product picture, and Save sits next to Add to cart.

        ![Product card with the wishlist button]({{image}})

        Figure: Product card with the heart button {#fig:card}

        # Data

        Store one `wishlist_items` row per customer and product, with the date it was added. A guest wishlist lives in local storage and is merged into the account at sign-in.

        ```mermaid
        flowchart LR
          Card[Product card] -->|heart| Api[POST /wishlist]
          Api --> Db[(wishlist_items)]
          Guest[Guest browser] -->|sign in| Merge[Merge local items]
          Merge --> Db
        ```

        Figure: Saving and merging wishlist items {#fig:flow}

        # Open question

        ```decision
        id: limit
        kind: choice
        prompt: Should a wishlist have a size limit?
        - No limit
        - 100 items
        - 500 items
        ```

        # Rollout

        Ship behind the `wishlist` feature flag, first to staff accounts, then to 10% of customers.
        """;

    public const string Search = """
        # Move product search to Postgres full-text

        Replace the hosted search service with a `tsvector` column on `products`.

        ## Steps

        1. Add the column and a GIN index.
        2. Fill it in a background job.
        3. Switch the search endpoint behind a flag.
        """;

    public const string RateLimit = """
        # Rate-limit the login endpoint

        Allow ten failed logins per account and per IP address in fifteen minutes, then answer 429.

        ## Storage

        Keep the counters in Redis with a fifteen-minute expiry.
        """;

    public const string Emails = """
        # Send order emails through a queue

        Order confirmation emails are sent inside the request today. Move them to a background queue.

        ## Retries

        Retry three times with backoff, then park the message.
        """;

    public const string Coupons = """
        # Remove the legacy coupon service

        Coupons moved to the pricing service last quarter. Delete the old service and its database.
        """;

    public const string ApiVersioning = """
        # Version the public REST API

        Put the version in the path, starting with `/v1`, and keep each version for twelve months.
        """;

    public const string Checkout = """
        # Checkout architecture review

        This review looks at the checkout service as it runs today and lists what to change before the holiday season.

        ## Summary

        Checkout works, but two parts carry most of the risk: the synchronous call to the payment provider and the stock check, which locks rows for too long. [@fig:flow] shows the flow and [@tab:latency] lists the slowest steps.

        ## Current flow

        ```mermaid
        flowchart LR
          Web[Web shop] -->|place order| Checkout
          Checkout -->|reserve items| Stock
          Checkout -->|authorise card| Payments
          Checkout -->|write order| Orders[(Orders)]
        ```

        Figure: Checkout flow today {#fig:flow}

        ## Payment provider

        Card data never reaches the checkout service. The provider handles it, which keeps checkout out of PCI DSS scope [^pci]. Every authorisation already sends an idempotency key [^idempotency].

        ## Latency

        Table: Slowest checkout steps at peak {#tab:latency}
        | Step | p50 | p95 |
        | --- | ---: | ---: |
        | Reserve items | 40 ms | 310 ms |
        | Authorise card | 220 ms | 900 ms |
        | Write order | 15 ms | 60 ms |

        ## Recommendations

        1. Reserve stock with a short-lived hold instead of a row lock.
        2. Retry the authorisation once with the same idempotency key.
        3. Alert when p95 for Reserve items goes above 250 ms.

        [^pci]: PCI Security Standards Council, "Payment Card Industry Data Security Standard," v4.0, 2022. https://www.pcisecuritystandards.org
        [^idempotency]: IETF HTTPAPI Working Group, "The Idempotency-Key HTTP Header Field," Internet-Draft, 2023. https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/
        """;

    public const string ReleaseChecklist = """
        # Release checklist

        - Tag the release from `main`.
        - Run the smoke tests against staging.
        - Announce the release in the changelog.
        """;

    public const string Onboarding = """
        # Onboarding guide for new developers

        Clone the repository, run `make setup`, and start the shop with `make dev`.
        """;

    public const string DependencyAudit = """
        # Dependency audit

        Twelve packages are more than one major version behind. None has a known vulnerability.
        """;

    public const string AccessibilityAudit = """
        # Accessibility audit

        The product page passes WCAG 2.2 AA apart from two colour-contrast issues in the price badge.
        """;

    public const string SearchNotes = """
        # Search index notes

        How the product search index is built, refreshed, and rebuilt.
        """;

    // A small wireframe the agent attaches to the wishlist plan as a stored image.
    public const string Wireframe = """
        <html><body style="margin:0;background:#f4f5f7;font:15px system-ui,sans-serif;color:#1f2328">
        <div id="card" style="width:420px;padding:24px">
          <div style="background:#fff;border:1px solid #d0d7de;border-radius:12px;overflow:hidden">
            <div style="height:170px;background:#e6e9ee;position:relative">
              <div style="position:absolute;right:14px;top:14px;width:40px;height:40px;border-radius:20px;background:#fff;border:2px solid #cf222e;color:#cf222e;font-size:22px;line-height:40px;text-align:center">&#9825;</div>
              <div style="position:absolute;left:150px;top:55px;width:120px;height:60px;border:2px dashed #8c959f;border-radius:8px"></div>
            </div>
            <div style="padding:16px">
              <div style="font-weight:600">Trail running shoe</div>
              <div style="color:#57606a;margin-top:4px">$89.00</div>
              <div style="display:flex;gap:8px;margin-top:14px">
                <div style="flex:1;background:#1f6feb;color:#fff;border-radius:8px;padding:9px;text-align:center">Add to cart</div>
                <div style="border:1px solid #d0d7de;border-radius:8px;padding:9px 12px">&#9825; Save</div>
              </div>
            </div>
          </div>
        </div>
        </body></html>
        """;
}