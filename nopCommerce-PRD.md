# nopCommerce — Product Requirements Document

**Version:** 1.0  
**Source:** https://github.com/nopSolutions/nopCommerce  
**Purpose:** Complete functional inventory for E2E test planning and coverage analysis  
**Codebase analyzed:** `src/` (NopCommerce.sln, .NET 10.0 target)

---

## 1. Executive Summary

nopCommerce is an open-source ASP.NET Core e-commerce platform providing a full online store (storefront) and administrative back office. The solution is organized into layered projects:

| Layer | Project | Responsibility |
|-------|---------|----------------|
| Domain | `Nop.Core` | Entities, settings, enums (30 domain modules) |
| Data | `Nop.Data` | EF Core mappings, FluentMigrator migrations |
| Business | `Nop.Services` | Business logic, integrations, scheduled tasks |
| Web Framework | `Nop.Web.Framework` | MVC infrastructure, admin menu, routing helpers |
| Presentation | `Nop.Web` | Storefront MVC + Admin area (`Areas/Admin`) |
| Extensions | `src/Plugins/` | 32 built-in plugins (payment, shipping, tax, widgets, misc) |
| Tests | `Nop.Tests` | Unit/integration tests |

**Tech stack (from codebase):** ASP.NET Core MVC on .NET 10.0; supports SQL Server, PostgreSQL, and MySQL; Docker-ready; async throughout; plugin-based extensibility via `IPlugin`, `IRouteProvider`, `IAdminMenuPlugin`, `IScheduleTask`, and widget zones.

**Scope of this PRD:** All core platform capabilities derived from domain models (`Nop.Core/Domain`), service interfaces (`Nop.Services`), public controllers (`Nop.Web/Controllers`), admin controllers (`Areas/Admin/Controllers`), admin menu (`AdminMenu.cs`), and built-in plugins (`plugin.json` files). The commercial Web API product is referenced but not implemented in this repository.

---

## 2. User Roles & Personas

| Role | Description | Access Level |
|------|-------------|--------------|
| **Guest** | Unauthenticated visitor; can browse catalog, use cart (if allowed), checkout anonymously (if enabled), subscribe to newsletter | Storefront only; system role `Guests` |
| **Registered Customer** | Authenticated shopper with My Account, order history, addresses, wishlists, reviews, GDPR tools | Storefront + customer account area; system role `Registered` |
| **Vendor** | Marketplace seller; can apply for vendor account and manage vendor profile after approval | Storefront vendor pages + vendor profile management; system role `Vendors` |
| **Administrator** | Store operator with granular ACL permissions (catalog, orders, customers, configuration, reports) | Full admin panel at `/admin`; system role `Administrators` |
| **Search Engine** | System account for crawler/bot activity | Internal; assigned `Guests` role |
| **Background Task** | System account for scheduled task execution context | Internal; assigned `Guests` role |

**Customer role attributes** (from `CustomerRole` entity): free shipping flag, tax exempt, active/inactive, password lifetime enforcement, tax display type override, auto-assignment on product purchase.

**Admin access control:** Permission-based ACL via `StandardPermission` (Customers, Orders, Catalog, Promotions, ContentManagement, Configuration, Reports, System). Permissions are assigned to customer roles; admin users hold the `Administrators` role.

**Special admin capabilities:** Customer impersonation (`CustomersImpersionation`), GDPR management, activity log access, plugin install/uninstall/configure.

---

## 3. Storefront Modules

### 3.1 Homepage & Navigation

**Description:** Entry point and global navigation for the public store.

**Key Features:**
- Homepage rendering with widget zones (theme + Swiper slider plugin)
- Language switcher (`SetLanguage`)
- Currency switcher (`SetCurrency`)
- Tax display type switcher (`SetTaxType` — incl/excl tax)
- Theme switcher (`SetStoreTheme`)
- Store-closed page when store is disabled
- HTML sitemap and XML sitemap for SEO
- `robots.txt` generation
- EU cookie law consent tracking
- CMS menu system (admin-configured menus via `Menu` domain)

**User Roles:** Guest, Registered Customer, Vendor, Administrator (when browsing storefront)

**Config Options:** `StoreInformationSettings` (store closed, default theme), `SeoSettings`, `LocalizationSettings`, widget configuration

---

### 3.2 Product Catalog & Search

**Description:** Browse and discover products by category, manufacturer, vendor, tag, filter levels, and full-text search.

**Key Features:**
- Category pages with sorting, filtering, paging, AJAX product loading
- Manufacturer listing and manufacturer product pages
- Vendor listing and vendor storefront pages (when multi-vendor enabled)
- Vendor reviews display
- Product tag pages and popular tags listing
- New products page with RSS feed (`/newproducts`, `/newproducts/rss`)
- Product search with filters (price range, manufacturer, specification attributes)
- Search autocomplete and search term history (registered customers)
- Filter-level (YMM/hierarchical) search for compatible products
- SEO-friendly URLs via `UrlRecord` slug routing
- ACL and store-mapping aware product visibility

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CatalogSettings` — `ProductSearchEnabled`, `ProductSearchAutoCompleteEnabled`, `AllowProductSorting`, `DefaultViewMode`, `UseAjaxCatalogProductsLoading`, `EnablePriceRangeFiltering`, `EnableManufacturerFiltering`, `EnableSpecificationAttributeFiltering`, `IgnoreAcl`, `IgnoreStoreLimitations`

---

### 3.3 Product Detail Page

**Description:** Full product presentation with purchasing options, media, and social/sharing features.

**Key Features:**
- Product details by SEO slug or ID (supports grouped products, simple products, downloadable products)
- Product attributes (dropdown, radio, checkbox, text, date, file upload) with dynamic price/SKU/stock/image updates
- Product attribute combinations (variants) with individual SKU, price, stock
- Tier pricing, special prices, rental products, recurring products
- Associated products (bundles/grouped)
- Cross-sell and related products
- Product videos and picture galleries
- Estimated shipping calculator on product page
- Stock availability display and back-in-stock subscription popup
- Gift card products (recipient fields)
- Sample/downloadable product handling
- Edit-from-cart mode (modify cart line item configuration)

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CatalogSettings` — `ShowSkuOnProductDetailsPage`, `ShowGtin`, `ShowFreeShippingNotification`, `DisplayFromPrices`, `ProductUrlStructureTypeId`

---

### 3.4 Shopping Cart

**Description:** Manage items before checkout including cart, wishlist, coupons, and gift cards.

**Key Features:**
- Shopping cart page with quantity update, item removal
- Add to cart from catalog (quick-add) and product details
- Checkout attributes on cart (custom fields, file uploads)
- Discount coupon apply/remove
- Gift card coupon apply/remove
- Shipping estimate on cart
- Terms of service acceptance (configurable on cart page)
- Wishlist (default + multiple custom named wishlists)
- Move wishlist items to cart; share wishlist via email
- Add/edit/delete custom wishlists (AJAX)
- Mini shopping cart widget (theme)

**User Roles:** Guest (cart if session allows), Registered Customer, Both

**Config Options:** `ShoppingCartSettings`, `OrderSettings.TermsOfServiceOnShoppingCartPage`, `RewardPointsSettings`

---

### 3.5 Checkout Flow

**Description:** Convert cart to order through multi-step or one-page checkout with address, shipping, payment, and confirmation.

**Key Features:**
- Checkout entry validation (cart not empty, minimum order amounts, allowed checkout)
- **Multi-step checkout:** Billing address → Shipping address → Shipping method → Payment method → Payment info → Confirm → Place order
- **One-page checkout (OPC):** All steps on single page with AJAX section saves
- Billing/shipping address selection from saved addresses or new address entry
- Pickup-in-store option (when pickup plugin enabled)
- Shipping method selection with rate calculation
- Payment method selection including reward points redemption
- Payment info capture (varies by payment plugin — manual card, PayPal, check/money order)
- Order review and confirm
- Redirect payment completion (`OpcCompleteRedirectionPayment`)
- Order completed/thank-you page
- Guest checkout (when `AnonymousCheckoutAllowed`)

**User Roles:** Guest (if anonymous checkout enabled), Registered Customer

**Config Options:** `OrderSettings` — `AnonymousCheckoutAllowed`, `OnePageCheckoutEnabled`, `CheckoutDisabled`, `MinOrderSubtotalAmount`, `MinOrderTotalAmount`, `TermsOfServiceOnOrderConfirmPage`

---

### 3.6 Customer Account

**Description:** Registration, authentication, profile management, and self-service account features.

**Key Features:**
- **Registration:** Standard, email validation, admin approval, or disabled registration types
- **Login/Logout:** Username or email login; phone OTP login (Twilio SMS plugin)
- **Multi-factor authentication:** Provider selection and configuration (Google Authenticator plugin)
- **Password recovery:** Email-based reset flow
- **Account activation:** Email validation link
- **My Account — Info:** Profile edit, newsletter opt-in/out, GDPR consent management, external auth unlink
- **My Account — Addresses:** CRUD saved addresses
- **My Account — Orders:** Order history, order details, PDF invoice, print view, cancel order, re-order, re-post payment
- **My Account — Recurring payments:** View, cancel, retry failed payments
- **My Account — Reward points:** Balance and history
- **My Account — Downloadable products:** List purchased downloads with user agreement gate
- **My Account — Change password**
- **My Account — Avatar upload/remove** (when enabled)
- **My Account — GDPR tools:** Export personal data (Excel), request account deletion
- **My Account — Gift card balance check**
- **My Account — MFA settings**
- **My Account — Product reviews:** List submitted reviews
- **My Account — Return requests:** List submitted returns
- **My Account — Back-in-stock subscriptions:** Manage subscriptions
- Username availability AJAX check

**User Roles:** Registered Customer (primary); Guest for registration/login flows

**Config Options:** `CustomerSettings` — `UsernamesEnabled`, `UserRegistrationType`, password rules, profile field enable/require flags, `AllowCustomersToUploadAvatars`, `AllowViewingProfiles`, `AcceptPrivacyPolicyEnabled`, `NewsletterEnabled`

---

### 3.7 Reviews & Ratings

**Description:** Customer product reviews with optional approval workflow and helpfulness voting.

**Key Features:**
- Submit product review (rating, title, text, optional review types)
- Review helpfulness voting
- View approved reviews on product detail page
- Customer review history in My Account
- Admin moderation (approve/delete) — admin side

**User Roles:** Registered Customer (submit); Guest (view only unless `AllowAnonymousUsersToReviewProduct`)

**Config Options:** `CatalogSettings` — `ProductReviewsMustBeApproved`, `AllowAnonymousUsersToReviewProduct`; review types managed in admin

---

### 3.8 Product Comparison

**Description:** Side-by-side comparison of selected products.

**Key Features:**
- Add/remove products to compare list (AJAX from catalog/details)
- Compare products page
- Clear compare list

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CatalogSettings.CompareProductsEnabled`, `CompareProductsNumber`

---

### 3.9 Recently Viewed Products

**Description:** Track and display products the customer recently browsed.

**Key Features:**
- Recently viewed products page
- Automatic tracking on product detail views

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CatalogSettings.RecentlyViewedProductsEnabled`, `RecentlyViewedProductsNumber`

---

### 3.10 Newsletter

**Description:** Email newsletter subscription management.

**Key Features:**
- Subscribe/unsubscribe via footer widget (AJAX)
- Double opt-in activation via email link
- Subscription types (when configured)

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CustomerSettings.NewsletterEnabled`, `CustomerSettings.HideNewsletterBlock`

---

### 3.11 Contact Us

**Description:** Store and vendor contact forms.

**Key Features:**
- Store contact us form (name, email, enquiry)
- Contact vendor form (per vendor page)
- Custom contact form attributes (admin-configured fields)

**User Roles:** Guest, Registered Customer, Both

**Config Options:** Contact form attributes in admin; `CommonSettings`

---

### 3.12 Blog

**Description:** Public blog with posts, tags, comments, and RSS.

**Key Features:**
- Blog post list with paging
- Filter by tag or month
- Blog post detail with comments
- Submit blog comment (with approval workflow)
- Blog RSS feed

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `BlogSettings` — enabled, posts per page, allow comments, etc.

---

### 3.13 CMS Topics

**Description:** Static content pages (About Us, Terms, Privacy, etc.).

**Key Features:**
- Topic pages by SEO slug
- Password-protected topics with authentication
- Topic popup display mode

**User Roles:** Guest, Registered Customer, Both

**Config Options:** Per-topic settings (include in sitemap, password protected, display order)

---

### 3.14 Orders & Shipments (Customer View)

**Description:** Post-purchase order tracking and document access.

**Key Features:**
- Order details with line items, totals, addresses, payment/shipping status
- PDF invoice download
- Print-friendly order view
- Shipment details with tracking number
- Cancel order (when allowed)
- Re-order (add all items back to cart)
- Re-post payment for unpaid orders

**User Roles:** Registered Customer

**Config Options:** `OrderSettings.AllowCustomersCancelOrders`, `OrderSettings.IsReOrderAllowed`

---

### 3.15 Return Requests

**Description:** Customer-initiated product return workflow.

**Key Features:**
- Create return request for order items (reason, quantity, comments)
- Upload supporting files for return
- View return request history in My Account

**User Roles:** Registered Customer

**Config Options:** `OrderSettings.ReturnRequestsEnabled`, `OrderSettings.NumberOfDaysReturnRequestAvailable`

---

### 3.16 Vendor (Marketplace)

**Description:** Vendor application and profile self-service.

**Key Features:**
- Apply for vendor account (name, email, description)
- Edit vendor profile (when approved)
- Remove vendor picture
- Public vendor catalog pages (see Catalog module)

**User Roles:** Registered Customer (apply); Vendor (manage profile)

**Config Options:** `VendorSettings` — enable vendors, terms of service, allow search, etc.

---

### 3.17 Private Messages

**Description:** Customer-to-customer private messaging.

**Key Features:**
- Inbox and sent messages
- Compose and send message
- View message (marks read)
- Delete messages; mark unread

**User Roles:** Registered Customer

**Config Options:** `CustomerSettings.AllowPrivateMessages`

---

### 3.18 Public Profiles

**Description:** Viewable public customer profile pages.

**Key Features:**
- Public profile page by customer ID

**User Roles:** Guest, Registered Customer (view); profile owner

**Config Options:** `CustomerSettings.AllowViewingProfiles`

---

### 3.19 Back-in-Stock Subscriptions

**Description:** Notify customers when out-of-stock products become available.

**Key Features:**
- Subscribe/unsubscribe popup on product page
- Manage subscriptions in My Account

**User Roles:** Registered Customer

**Config Options:** `CatalogSettings` — allow back-in-stock subscriptions, notify store owner

---

### 3.20 Product Sharing & Email-a-Friend

**Description:** Share products and wishlists via email.

**Key Features:**
- Email product to a friend
- Email wishlist to a friend

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `CatalogSettings.EmailAFriendEnabled`, `CatalogSettings.AllowAnonymousUsersToEmailAFriend`

---

### 3.21 Affiliates (Storefront)

**Description:** Affiliate referral tracking via affiliate ID in URL.

**Key Features:**
- Affiliate referral cookie/session tracking (via `AffiliateService`)
- Commission attribution on orders

**User Roles:** Guest, Registered Customer (referred traffic)

**Config Options:** `AffiliateSettings`

---

### 3.22 Gift Cards

**Description:** Purchase and redeem gift cards.

**Key Features:**
- Gift card product purchase with recipient message
- Apply gift card coupon at cart/checkout
- Check gift card balance (My Account)

**User Roles:** Guest, Registered Customer, Both

**Config Options:** `OrderSettings` — gift card activation/deactivation rules

---

### 3.23 Reward Points

**Description:** Loyalty points earning and redemption.

**Key Features:**
- Earn points on purchases (configurable)
- Redeem points at checkout
- View points history in My Account

**User Roles:** Registered Customer

**Config Options:** `RewardPointsSettings` — enabled, exchange rate, minimum points, activation delay

---

### 3.24 Price Lists (Customer-Facing)

**Description:** Customer-specific pricing via price list assignments.

**Key Features:**
- Role/customer-specific prices applied at cart/checkout
- Price list strategy (minimal price, etc.)

**User Roles:** Registered Customer (when assigned)

**Config Options:** `CatalogSettings.PriceListStrategy`; admin-managed price lists

---

### 3.25 RFQ — Request for Quote (Plugin)

**Description:** Request quotes instead of/in addition to direct purchase.

**Key Features:**
- Submit quote requests from storefront
- View/manage quotes (customer-facing controller in RFQ plugin)

**User Roles:** Registered Customer, Guest (per plugin config)

**Config Options:** RFQ plugin settings

---

### 3.26 Forums (Plugin)

**Description:** Community discussion forums.

**Key Features:**
- Forum groups, forums, topics, posts
- Active discussions, subscriptions, profile links

**User Roles:** Registered Customer (primary)

**Config Options:** Forums plugin settings

---

### 3.27 News (Plugin)

**Description:** Store news articles (separate from blog).

**Key Features:**
- News list and news item detail pages
- Comments (when enabled)

**User Roles:** Guest, Registered Customer, Both

**Config Options:** News plugin settings

---

### 3.28 Polls (Plugin)

**Description:** Storefront polls/surveys.

**Key Features:**
- Display poll widget
- Vote on poll answers

**User Roles:** Guest, Registered Customer, Both

**Config Options:** Polls plugin settings

---

## 4. Admin Panel Modules

Admin area accessible at `/admin` with 11 top-level menu sections defined in `AdminMenu.cs`.

### 4.1 Dashboard

**Description:** Admin home with KPI widgets and summary reports.

**Key Features:**
- Dashboard home page
- Order statistics charts (load by period)
- Bestseller brief reports (by quantity, by amount)
- Order average report
- Incomplete order report

**User Roles:** Administrator (with appropriate report permissions)

**Config Options:** N/A

---

### 4.2 Product Management

**Description:** Full product lifecycle management including variants, attributes, inventory, media, SEO, and pricing.

**Key Features:**
- Product list with advanced search/filter
- Create, edit, delete products (single and bulk delete)
- Bulk edit mode
- Copy product
- Product types: simple, grouped, downloadable, recurring, rental
- **Info tab:** Name, SKU, GTIN, prices, tax/shipping categories, inventory method, warehouses, min/max qty, pre-order, customer enters price
- **Product attributes:** Attribute mappings, values, combinations, conditional attributes
- **Attribute combinations:** SKU, GTIN, price, stock per combination
- **Tier prices**
- **Associated products** (grouped)
- **Related products** and **cross-sell products**
- **Filter level values** (YMM)
- **Pictures and videos**
- **Product tags**
- **Specification attributes**
- **SEO:** Search engine friendly name, meta title/description/keywords
- **ACL and store mapping**
- **Required products**
- **Stock quantity history**
- **Export/import** (Excel)
- **AI full description generator** (Artificial Intelligence settings)
- **Pre-translate** product content
- SKU reservation warnings

**User Roles:** Administrator (`Catalog.Products*` permissions)

**Config Options:** `CatalogSettings`, `ProductEditorSettings` (which tabs visible)

---

### 4.3 Category Management

**Description:** Hierarchical product category tree.

**Key Features:**
- Category CRUD with parent/child hierarchy
- Category pictures, SEO, ACL, store mapping
- Featured products on category
- Category templates
- Export/import categories

**User Roles:** Administrator (`Catalog.Categories*` permissions)

**Config Options:** `CatalogSettings`, category templates

---

### 4.4 Manufacturer Management

**Description:** Brand/manufacturer catalog organization.

**Key Features:**
- Manufacturer CRUD
- Manufacturer pictures, SEO, ACL, store mapping
- Featured products on manufacturer
- Manufacturer templates
- Export/import manufacturers

**User Roles:** Administrator (`Catalog.Manufacturer*` permissions)

**Config Options:** Manufacturer templates

---

### 4.5 Product Attributes, Specification Attributes, Checkout Attributes

**Description:** Reusable attribute definitions for products and checkout.

**Key Features:**
- **Product attributes:** Define attributes (dropdown, radio, etc.) and predefined values
- **Specification attributes:** Filterable product specs with groups
- **Checkout attributes:** Custom fields collected at cart/checkout (text, dropdown, file upload, etc.)

**User Roles:** Administrator

**Config Options:** Per-attribute settings (required, shippable, tax exempt)

---

### 4.6 Product Reviews & Review Types

**Description:** Moderate customer product reviews.

**Key Features:**
- Review list with approve/disapprove
- Edit/delete reviews
- Review types (additional rating dimensions)

**User Roles:** Administrator

**Config Options:** `CatalogSettings.ProductReviewsMustBeApproved`

---

### 4.7 Product Tags & Filter Level Values

**Description:** Tag-based organization and hierarchical filter values (e.g., Year/Make/Model).

**Key Features:**
- Product tag CRUD
- Filter level value CRUD with import/export

**User Roles:** Administrator

**Config Options:** `CatalogSettings`, filter level settings

---

### 4.8 Price Lists

**Description:** Customer-segment-specific pricing.

**Key Features:**
- Price list CRUD
- Assign products with custom prices per price list
- Import/export price lists

**User Roles:** Administrator

**Config Options:** `CatalogSettings.PriceListStrategy`

---

### 4.9 Order Management

**Description:** Complete order lifecycle from placement through payment, fulfillment, and cancellation.

**Key Features:**
- Order list with filters (status, payment, shipping, date, store)
- Order detail view/edit
- **Order actions:** Cancel, capture, mark as paid, refund (online/offline), partial refund, void (online/offline)
- Change order status
- Edit billing/shipping addresses
- Edit order items (quantity, price, delete, add products)
- Edit order totals, shipping method, credit card info
- Order notes (internal/customer-visible)
- PDF invoice (single, bulk, selected)
- Export orders (Excel, XML); import orders (Excel)
- Delete orders
- **Shipments:** Create shipment, set tracking number, mark shipped/ready for pickup/delivered, packaging slip PDF, bulk status updates
- Dashboard order reports embedded

**User Roles:** Administrator (`Orders.*` permissions)

**Config Options:** `OrderSettings` — complete when delivered, auto-cancel unpaid, PDF invoice attachments

---

### 4.10 Return Requests

**Description:** Process customer return requests.

**Key Features:**
- Return request list
- Approve/reject/change status
- Edit return request details

**User Roles:** Administrator

**Config Options:** `OrderSettings.ReturnRequestsEnabled`

---

### 4.11 Recurring Payments

**Description:** Manage subscription/recurring payment schedules.

**Key Features:**
- Recurring payment list
- View history, cancel, process next payment

**User Roles:** Administrator

**Config Options:** Product recurring settings

---

### 4.12 Gift Cards

**Description:** Issue and manage gift cards.

**Key Features:**
- Gift card CRUD
- Set initial value, remaining amount, active/used state
- Assign to customer, add message

**User Roles:** Administrator

**Config Options:** `OrderSettings` gift card activation rules

---

### 4.13 Current Carts & Wishlists

**Description:** View active shopping carts and wishlists across customers.

**Key Features:**
- Current shopping cart list
- Current wishlist list

**User Roles:** Administrator

**Config Options:** N/A

---

### 4.14 Customer Management

**Description:** Customer account administration.

**Key Features:**
- Customer list with search (email, username, role, company, IP, etc.)
- Create, edit, delete customers
- Manage customer roles assignment
- Manage addresses
- View order history
- Impersonate customer (login as customer)
- Send welcome/activation emails
- Export/import customers (Excel)
- Customer attributes (custom fields)
- Online customers list
- GDPR log
- Reward points adjustment

**User Roles:** Administrator (`Customers.*` permissions)

**Config Options:** `CustomerSettings`

---

### 4.15 Customer Roles

**Description:** Define roles with permissions, tax/shipping benefits.

**Key Features:**
- Role CRUD (except system roles deletion)
- Assign ACL permissions to roles
- Configure free shipping, tax exempt, password lifetime, purchased-with-product auto assignment

**User Roles:** Administrator

**Config Options:** Per-role settings on entity

---

### 4.16 Vendor Management

**Description:** Marketplace vendor administration.

**Key Features:**
- Vendor CRUD
- Approve/block vendors
- Vendor attributes (custom fields)
- Manage vendor notes
- Vendor product association

**User Roles:** Administrator

**Config Options:** `VendorSettings`

---

### 4.17 Activity Log

**Description:** Audit trail of admin and system activities.

**Key Features:**
- Activity log list with filters
- Activity log types management
- Delete log entries

**User Roles:** Administrator

**Config Options:** `CustomerActivityLogSettings`

---

### 4.18 Discount & Promotions Engine

**Description:** Rule-based discount system with requirements and coupons.

**Key Features:**
- Discount CRUD (percentage, fixed amount, free shipping, etc.)
- Discount requirements (role, product, category, spending threshold — extensible via plugins)
- Coupon codes (single-use, multi-use)
- Schedule (start/end dates)
- Assign to categories, manufacturers, products
- Cumulative or exclusive discounts
- Discount usage history

**User Roles:** Administrator

**Config Options:** `CatalogSettings.IgnoreDiscounts`; discount requirement plugins

---

### 4.19 Affiliates

**Description:** Affiliate program management.

**Key Features:**
- Affiliate CRUD
- View affiliated orders
- Set friendly URL name, active flag

**User Roles:** Administrator

**Config Options:** `AffiliateSettings`

---

### 4.20 Newsletter & Campaigns

**Description:** Email marketing list and campaign management.

**Key Features:**
- Newsletter subscriber list (subscribe/unsubscribe, import/export)
- Newsletter subscription types
- Email campaigns (create, send mass emails to segments)
- Message templates for campaigns

**User Roles:** Administrator

**Config Options:** `CustomerSettings.NewsletterEnabled`

---

### 4.21 Reminders

**Description:** Automated reminder emails for abandoned carts, incomplete orders, and incomplete registrations.

**Key Features:**
- Configure reminder rules
- View reminder message history
- Backed by scheduled tasks

**User Roles:** Administrator

**Config Options:** Reminder settings per type

---

### 4.22 Tax Management

**Description:** Tax categories and provider configuration.

**Key Features:**
- Tax categories CRUD
- Tax providers list (Fixed, Avalara plugins)
- Configure tax provider settings
- Tax transaction log (Avalara plugin)

**User Roles:** Administrator

**Config Options:** `TaxSettings` — default tax address, display type, prices include tax

---

### 4.23 Shipping & Fulfillment

**Description:** Shipping providers, warehouses, pickup points, and delivery dates.

**Key Features:**
- Shipping providers (Fixed by weight/total, UPS)
- Shipping method restrictions by country/role/store
- Warehouses CRUD
- Pickup points (Pickup in Store plugin)
- Delivery dates/ranges
- Measure units (weight, dimension)
- Shipment management (see Order Management)

**User Roles:** Administrator

**Config Options:** `ShippingSettings` — ship to same address, use warehouse location, etc.

---

### 4.24 Payment Methods

**Description:** Configure and restrict payment plugins.

**Key Features:**
- Payment methods list (Manual, Check/Money Order, PayPal Commerce)
- Payment method restrictions by country/role/store
- Per-plugin configuration pages

**User Roles:** Administrator

**Config Options:** Per payment plugin settings

---

### 4.25 Content Management — Topics

**Description:** CMS static pages administration.

**Key Features:**
- Topic CRUD with HTML content
- SEO, ACL, store mapping, password protection
- Include in top menu, footer, sitemap options

**User Roles:** Administrator

**Config Options:** Per-topic settings

---

### 4.26 Content Management — Menus

**Description:** Navigation menu builder.

**Key Features:**
- Menu CRUD with menu items
- Menu item types: topic, category, product, custom URL
- Menu templates

**User Roles:** Administrator

**Config Options:** Menu templates

---

### 4.27 Content Management — Blog

**Description:** Blog post and comment administration.

**Key Features:**
- Blog post CRUD
- Blog comment moderation (approve/delete)

**User Roles:** Administrator

**Config Options:** `BlogSettings`

---

### 4.28 Content Management — Message Templates

**Description:** Transactional email template management.

**Key Features:**
- Message template CRUD with tokens
- Per-store templates
- Test template sending

**User Roles:** Administrator

**Config Options:** `MessageTemplatesSettings`

---

### 4.29 Reports & Analytics

**Description:** Business intelligence reports.

**Key Features:**
- Sales summary report
- Low stock report
- Bestsellers report (by quantity, by amount)
- Products never purchased report
- Country sales report
- Registered customers report
- Customers by order total report
- Customers by number of orders report
- Export capabilities

**User Roles:** Administrator (`Reports.*` permissions)

**Config Options:** N/A

---

### 4.30 Email & Notifications

**Description:** Email infrastructure and queued message management.

**Key Features:**
- Email accounts CRUD (SMTP settings)
- Queued emails list (view, resend, delete)
- Send queued emails scheduled task
- SMS providers (Twilio plugin)
- Workflow message service (order placed, shipped, etc.)

**User Roles:** Administrator

**Config Options:** `EmailAccountSettings`, SMTP per email account

---

### 4.31 Plugin / Theme Management

**Description:** Extension and presentation management.

**Key Features:**
- Local plugins list (install, uninstall, enable, disable)
- Plugin configuration pages
- Official marketplace feed
- Upload plugin (zip)
- Widget management (active widgets, display order, zones)
- Theme selection (store information settings)

**User Roles:** Administrator

**Config Options:** `PluginSettings`, widget zone configuration

---

### 4.32 Store Configuration & Multi-Store

**Description:** Multi-store setup and global settings.

**Key Features:**
- Store CRUD (name, URL, SSL, hosts, default language/currency)
- Store-scoped settings override
- **Settings pages:**
  - General common (store info, SEO, security, captcha, PDF, localization)
  - Customer/user settings
  - Order settings
  - Shipping settings
  - Tax settings
  - Catalog settings
  - Filter level settings
  - Shopping cart settings
  - Reward points settings
  - GDPR settings (consent items)
  - Vendor settings
  - Blog settings
  - Media settings
  - App settings (cache, distributed cache, Azure Blob, Cloudflare)
  - All settings (key-value editor)

**User Roles:** Administrator

**Config Options:** All `ISettings` implementations in `Nop.Core/Domain`

---

### 4.33 SEO Settings

**Description:** Search engine optimization configuration.

**Key Features:**
- SEO settings (page titles, meta, canonical URLs, microdata)
- URL records management (SEO names for entities)
- Sitemap configuration
- robots.txt settings
- SEO name templates per entity type

**User Roles:** Administrator

**Config Options:** `SeoSettings`, `AdminAreaSettings`

---

### 4.34 Security & Access Control

**Description:** Platform security administration.

**Key Features:**
- ACL (permission) management
- External authentication methods (Facebook)
- Multi-factor authentication methods (Google Authenticator)
- CAPTCHA settings (reCAPTCHA)
- Proxy settings
- Admin user security (IP restrictions via settings)
- GDPR consent management
- Encryption key management (data protection)

**User Roles:** Administrator

**Config Options:** `SecuritySettings`, `CaptchaSettings`, `ExternalAuthenticationSettings`

---

### 4.35 Directory & Localization

**Description:** Geographic, currency, and language configuration.

**Key Features:**
- Countries and states/provinces CRUD
- Currencies CRUD with exchange rates
- Languages CRUD with locale resources
- Import/export locale resources
- Measure units

**User Roles:** Administrator

**Config Options:** `LocalizationSettings`, `CurrencySettings`

---

### 4.36 System Maintenance

**Description:** System operations and diagnostics.

**Key Features:**
- System info (version, server, loaded assemblies)
- Log viewer (clear log)
- Warning list (system health checks)
- Maintenance tools (delete exported files, delete inactive customers, backup database message)
- Schedule tasks management (enable/disable, run now, edit intervals)
- Queued emails management
- Address attributes, customer attributes, vendor attributes, contact form attributes

**User Roles:** Administrator

**Config Options:** Schedule task intervals; maintenance permissions

---

### 4.37 Templates

**Description:** Display template assignment for catalog entities.

**Key Features:**
- Category templates
- Manufacturer templates
- Product templates
- Topic templates
- Menu item templates

**User Roles:** Administrator

**Config Options:** Template mapping per entity

---

### 4.38 Artificial Intelligence

**Description:** AI-assisted content generation.

**Key Features:**
- AI provider configuration
- Product full description generation
- Integration with product edit workflow

**User Roles:** Administrator

**Config Options:** `ArtificialIntelligenceSettings`

---

### 4.39 Media Management

**Description:** Picture and media administration.

**Key Features:**
- Picture management (upload, edit, delete)
- Multi-media storage (local, Azure Blob, Cloudflare Images plugins)
- Video support
- Download entity management
- elFinder file manager integration

**User Roles:** Administrator

**Config Options:** `MediaSettings` — default picture size, quality, multiple thumbs

---

### 4.40 Installation

**Description:** First-run setup wizard.

**Key Features:**
- Database configuration (SQL Server, PostgreSQL, MySQL)
- Admin account creation
- Sample data installation (optional)
- Store information setup
- Migration execution

**User Roles:** Unauthenticated (pre-install only)

**Config Options:** Connection string, data provider, sample data flag

---

## 5. Plugin Architecture

nopCommerce plugins implement `IPlugin` and optionally `IPaymentMethod`, `IShippingRateComputationMethod`, `ITaxProvider`, `IWidgetPlugin`, `IExternalAuthenticationMethod`, `IMultiFactorAuthenticationMethod`, `IExchangeRateProvider`, `ISearchProvider`, `IDiscountRequirementRule`, `IPickupPointProvider`, etc.

### Built-in Plugins (32 total from `src/Plugins/`)

| Plugin | Group | Capabilities |
|--------|-------|-------------|
| **Nop.Plugin.Payments.Manual** | Payment | Credit card manual entry; stores encrypted card data in DB |
| **Nop.Plugin.Payments.CheckMoneyOrder** | Payment | Check/money order offline payment |
| **Nop.Plugin.Payments.PayPalCommerce** | Payment | PayPal Commerce Platform; supports redirect, Apple Pay, webhooks, recurring payments |
| **Nop.Plugin.Shipping.FixedByWeightByTotal** | Shipping | Fixed fee or weight+order-total based shipping rates |
| **Nop.Plugin.Shipping.UPS** | Shipping | Real-time UPS shipping rate calculation |
| **Nop.Plugin.Pickup.PickupInStore** | Pickup | Configure pickup points for in-store pickup |
| **Nop.Plugin.Tax.FixedOrByCountryStateZip** | Tax | Fixed or geo-based (country/state/zip) tax rates |
| **Nop.Plugin.Tax.Avalara** | Tax | AvaTax cloud tax calculation, certificates, address validation, tax transaction log |
| **Nop.Plugin.ExchangeRate.EcbExchange** | Exchange rate | ECB European Central Bank exchange rates |
| **Nop.Plugin.ExternalAuth.Facebook** | External auth | Facebook OAuth login |
| **Nop.Plugin.MultiFactorAuth.GoogleAuthenticator** | MFA | TOTP two-factor authentication |
| **Nop.Plugin.DiscountRules.CustomerRoles** | Discount rule | Discount requirement: customer must be in specific role |
| **Nop.Plugin.Widgets.GoogleAnalytics** | Widget | Google Analytics / GA4 e-commerce tracking |
| **Nop.Plugin.Widgets.FacebookPixel** | Widget | Facebook Pixel event tracking |
| **Nop.Plugin.Widgets.Swiper** | Widget | Homepage/main slider with configurable slides |
| **Nop.Plugin.Widgets.Jotform** | Widget | Jotform AI chatbot agent embed |
| **Nop.Plugin.Search.Lucene** | Search | Full-text product search via Lucene index |
| **Nop.Plugin.Sms.Twilio** | SMS | Twilio OTP for phone login/verification |
| **Nop.Plugin.Misc.Brevo** | Misc | Brevo (Sendinblue) email/marketing sync |
| **Nop.Plugin.Misc.Omnisend** | Misc | Omnisend omnichannel marketing integration |
| **Nop.Plugin.Misc.Zettle** | Misc | PayPal Zettle POS product/inventory sync |
| **Nop.Plugin.Misc.Dynamics365** | Misc | Microsoft Dynamics 365 CRM sync |
| **Nop.Plugin.Misc.PowerBI** | Misc | Microsoft Power BI reporting integration |
| **Nop.Plugin.Misc.AzureBlob** | Misc | Azure Blob Storage for pictures/thumbs |
| **Nop.Plugin.Misc.CloudflareImages** | Misc | Cloudflare Images for picture storage |
| **Nop.Plugin.Misc.Forums** | Misc | Community forums (groups, topics, posts) |
| **Nop.Plugin.Misc.News** | Misc | News articles with admin CRUD |
| **Nop.Plugin.Misc.Polls** | Misc | Storefront polls |
| **Nop.Plugin.Misc.RFQ** | Misc | Request for Quote and quote management |
| **Nop.Plugin.Misc.OmnibusDirective** | Misc | EU Omnibus Directive lowest-price compliance |
| **Nop.Plugin.Misc.NopMobileApp** | Misc | Mobile app helper/config |
| **Nop.Plugin.Misc.WebApi.Frontend** | Misc | Placeholder page for commercial Web API product (no REST endpoints in repo) |

**Plugin extension points:**
- Admin menu injection via `AdminMenuCreatedEvent`
- Routes via `IRouteProvider`
- Widget zones via `IWidgetPlugin`
- Scheduled tasks via `IScheduleTask`
- Event consumers via `IConsumer<T>`

---

## 6. Integration Points

### Payment Gateways
| Provider | Plugin | Integration Type |
|----------|--------|-----------------|
| Manual credit card | `Payments.Manual` | On-site form; payment info stored in order |
| Check/Money Order | `Payments.CheckMoneyOrder` | Offline/manual confirmation |
| PayPal Commerce | `Payments.PayPalCommerce` | REST API, webhooks, redirect flow, Apple Pay |

### Shipping Providers
| Provider | Plugin | Integration Type |
|----------|--------|-----------------|
| Fixed/Weight/Total | `Shipping.FixedByWeightByTotal` | Admin-configured rate tables |
| UPS | `Shipping.UPS` | UPS API rate calculation |
| Pickup in Store | `Pickup.PickupInStore` | Pickup point addresses |

### Tax Providers
| Provider | Plugin | Integration Type |
|----------|--------|-----------------|
| Fixed/Geo | `Tax.FixedOrByCountryStateZip` | Admin-configured rates |
| Avalara AvaTax | `Tax.Avalara` | Cloud API, address validation, certificates |

### Email / SMTP
- Built-in `QueuedEmail` system with SMTP via `EmailAccount` entities
- Workflow messages via `WorkflowMessageService` (order events, registration, etc.)
- Brevo plugin for external marketing sync
- Campaign mass-email sending from admin

### SMS
- Twilio plugin for OTP authentication

### External Authentication
- Facebook OAuth (`ExternalAuth.Facebook`)

### Multi-Factor Authentication
- Google Authenticator TOTP (`MultiFactorAuth.GoogleAuthenticator`)

### Exchange Rates
- ECB exchange rate provider (scheduled `UpdateExchangeRateTask`)

### Marketing Integrations
- Omnisend (customer/cart sync)
- Brevo (contact sync)
- Facebook Pixel, Google Analytics (tracking widgets)

### ERP / CRM
- Microsoft Dynamics 365 plugin
- PayPal Zettle POS sync

### Media / CDN
- Azure Blob Storage plugin
- Cloudflare Images plugin

### Search
- Lucene full-text search provider

### API Endpoints
**Core platform:** No REST API controllers in core source. Public endpoints are MVC actions and AJAX routes.

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/scheduletask/runtask?taskType=...` | POST | Execute scheduled background task |
| `/sitemap.xml` | GET | XML sitemap |
| `/robots.txt` | GET | Robots file |
| PayPal/Omnisend/Zettle plugin routes | Various | Webhook callbacks and OAuth |
| `Misc.WebApi.Frontend` | N/A | Admin placeholder only; full API is separate commercial product |

**Public AJAX routes (examples from `RouteProvider`):** cart operations, checkout OPC saves, catalog AJAX loading, search autocomplete, newsletter subscribe.

---

## 7. Non-Functional Capabilities

### Multi-Store Support
- Multiple stores with separate URLs, SSL, hosts
- Store-scoped settings, topics, message templates
- Store mapping on entities (products, categories, manufacturers, topics)
- Per-store currencies and languages

### Multi-Language / Localization
- Unlimited languages with flag icons
- Locale string resources (admin editable, import/export)
- Localized entity properties (products, categories, topics, etc.)
- SEO URLs per language
- RTL support via language configuration
- Auto-translation integration (`TranslationServiceType` domain)

### Multi-Currency
- Multiple currencies with primary store currency
- Real-time exchange rate updates (ECB provider + scheduled task)
- Currency conversion at display time
- Rounding rules per currency

### Mobile Responsiveness
- Responsive themes (DefaultClean and custom themes)
- Mobile-specific settings via `NopMobileApp` plugin helper
- Touch-friendly catalog AJAX loading

### Caching Strategy
- In-memory caching (`MemoryCacheManager`)
- Distributed caching: SQL Server, Redis, or memory distributed
- Redis synchronized memory cache for web farms
- Static cache vs. per-request cache patterns
- Cache event consumers invalidate on entity changes
- Scheduled `ClearCacheTask` (disabled by default)
- `CatalogSettings.CacheProductPrices` optional price caching

### Scheduled Tasks
| Task | Default Interval | Purpose |
|------|-----------------|---------|
| Send emails | 60s | Process queued email queue |
| Keep alive | 300s | Prevent app pool idle shutdown |
| Delete guests | 600s | Remove old guest customer records |
| Update exchange rates | 3600s | Refresh currency rates |
| Process abandoned carts | 1200s | Send reminder emails |
| Process incomplete orders | 3600s | Send reminder emails |
| Process incomplete registrations | 3600s | Send reminder emails |
| Auto-cancel unpaid orders | 3600s | Cancel stale unpaid orders |
| Clear cache | 600s | Clear application cache (disabled by default) |
| Clear log | 3600s | Truncate log (disabled by default) |
| Delete inactive customers (GDPR) | 86400s | GDPR cleanup (disabled by default) |
| Reset license check | 24 days | License validation reset |

### Security
- Password hashing with configurable complexity rules
- Account lockout after failed attempts (configurable)
- CAPTCHA on login, registration, contact forms (reCAPTCHA v2/v3)
- HTTPS/SSL enforcement per store
- ACL permission system
- GDPR consent logging and data export/deletion
- Honeypot and security headers
- Data protection API key persistence

### Performance & Scalability
- Async all the way through service layer
- Web farm support with shared Redis/SQL distributed cache
- Database support: SQL Server, PostgreSQL, MySQL
- Docker support (`Dockerfile`, docker-compose files)
- Full-text search via Lucene plugin
- AJAX catalog loading to reduce page loads
- Database indexes via FluentMigrator migrations

### Logging & Diagnostics
- Activity log (admin actions)
- System log (errors, warnings)
- System warnings page
- MiniProfiler support (development)

---

## 8. E2E Test Coverage Map (Summary Table)

| Module | Key User Flows | Priority |
|--------|---------------|----------|
| **Installation** | Fresh install with/without sample data; PostgreSQL/SQL Server setup | High |
| **Homepage & Navigation** | Load homepage; switch language/currency/tax display; cookie consent | High |
| **Category Catalog** | Browse category; sort/filter/page; AJAX load; ACL-restricted category | High |
| **Manufacturer Catalog** | Browse manufacturer; view all manufacturers | Medium |
| **Vendor Catalog** | Browse vendor; vendor product listing | Medium |
| **Product Search** | Basic search; autocomplete; advanced filters; filter-level search | High |
| **Product Detail** | View product; select attributes; see price/stock update; grouped product | High |
| **Add to Cart** | Quick-add from catalog; add from details; update quantities | High |
| **Wishlist** | Add to wishlist; custom wishlist CRUD; move to cart; email wishlist | Medium |
| **Shopping Cart** | Update cart; apply/remove coupon; apply/remove gift card; shipping estimate | High |
| **Checkout — Guest** | Anonymous checkout full flow (if enabled) | High |
| **Checkout — Registered** | One-page checkout; multi-step checkout; saved addresses | High |
| **Checkout — Payment** | Manual payment; Check/Money Order; PayPal Commerce redirect | High |
| **Checkout — Pickup** | Select pickup point at checkout | Medium |
| **Order Confirmation** | Thank-you page; order details email received | High |
| **Customer Registration** | Standard register; email validation register; admin approval register | High |
| **Customer Login** | Email login; username login; failed login; logout | High |
| **Password Recovery** | Request reset; confirm new password | High |
| **My Account — Profile** | Edit info; change password; avatar upload | Medium |
| **My Account — Addresses** | Add, edit, delete address | High |
| **My Account — Orders** | View history; order details; PDF invoice; cancel; re-order | High |
| **My Account — Returns** | Submit return request; view return status | Medium |
| **My Account — Downloads** | View downloadable products; accept user agreement; download | Medium |
| **My Account — Reward Points** | View balance and history; redeem at checkout | Medium |
| **My Account — GDPR** | Export data; request deletion | Low |
| **Product Reviews** | Submit review; view on product page; helpfulness vote | Medium |
| **Compare Products** | Add to compare; view compare page; clear list | Low |
| **Recently Viewed** | View product; see in recently viewed list | Low |
| **Newsletter** | Subscribe; unsubscribe; email activation link | Medium |
| **Contact Us** | Submit store contact form; contact vendor form | Medium |
| **Blog** | List posts; view post; submit comment | Low |
| **CMS Topics** | View topic page; password-protected topic unlock | Medium |
| **Back-in-Stock** | Subscribe on OOS product; receive notification | Low |
| **Vendor Application** | Apply as vendor; admin approve; vendor edit profile | Medium |
| **Private Messages** | Send, read, delete PM | Low |
| **Gift Cards** | Purchase gift card product; redeem at checkout; check balance | Medium |
| **Recurring Products** | Purchase recurring product; manage in My Account | Medium |
| **Affiliate** | Visit with affiliate ID; order attributes to affiliate | Low |
| **Admin Login** | Admin area login; MFA if enabled | High |
| **Admin Dashboard** | View dashboard widgets and reports | Medium |
| **Admin Products** | CRUD product; attributes; combinations; pictures; bulk edit | High |
| **Admin Categories** | CRUD category tree; assign products | High |
| **Admin Manufacturers** | CRUD manufacturer | Medium |
| **Admin Orders** | View order; change status; refund; capture; add shipment | High |
| **Admin Shipments** | Create shipment; set tracking; mark shipped/delivered | High |
| **Admin Customers** | CRUD customer; assign roles; impersonate | High |
| **Admin Discounts** | Create discount with coupon; apply at cart | High |
| **Admin Gift Cards** | Create gift card; verify redemption | Medium |
| **Admin Return Requests** | Approve/reject return | Medium |
| **Admin Tax** | Configure tax rates; verify tax at checkout | High |
| **Admin Shipping** | Configure shipping methods; verify rates at checkout | High |
| **Admin Payment** | Configure payment methods; restrict by country | High |
| **Admin Stores** | Create second store; store-scoped settings | Medium |
| **Admin Languages** | Add language; translate resource; view storefront | Medium |
| **Admin Currencies** | Add currency; exchange rate update | Medium |
| **Admin Topics/CMS** | Create topic; view on storefront | Medium |
| **Admin Blog** | Create post; view on storefront | Low |
| **Admin Message Templates** | Edit template; trigger email via order | Medium |
| **Admin Plugins** | Install/uninstall plugin; configure widget | Medium |
| **Admin Reports** | Run sales summary; low stock; bestsellers | Medium |
| **Admin SEO** | Edit SEO name; verify friendly URL | Medium |
| **Admin ACL** | Create role with limited permissions; verify access denied | Medium |
| **Admin Schedule Tasks** | Run send-emails task; verify queued email sent | Low |
| **Admin Import/Export** | Export products Excel; import products | Medium |
| **Admin AI** | Generate product description via AI | Low |
| **Forums Plugin** | Create topic; reply; view active discussions | Low |
| **News Plugin** | Publish news; view on storefront | Low |
| **Polls Plugin** | Create poll; vote on storefront | Low |
| **RFQ Plugin** | Submit quote request; admin respond | Medium |
| **PayPal Commerce Plugin** | Complete PayPal payment; webhook handling | High |
| **Avalara Tax Plugin** | Calculate tax via AvaTax; view transaction log | Medium |
| **UPS Shipping Plugin** | Get UPS rates at checkout | Medium |
| **Facebook Auth Plugin** | Login with Facebook | Medium |
| **Google Authenticator MFA** | Enable MFA; login with TOTP | Medium |
| **Twilio SMS Plugin** | Phone OTP login | Medium |
| **Lucene Search Plugin** | Full-text search index rebuild and search | Medium |
| **Google Analytics Widget** | Verify tracking script rendered | Low |
| **Swiper Widget** | Configure slider; verify homepage slides | Low |
| **Multi-Store** | Switch store URL; verify store-specific catalog | Medium |
| **Store Closed** | Enable store closed; verify closed page | Low |
| **GDPR Consent** | Accept consent at register; view GDPR log in admin | Medium |

---

## Appendix A — Domain Modules Reference

The following 30 domain modules in `Nop.Core/Domain/` underpin the features above:

Affiliates, ArtificialIntelligence, Attributes, Blogs, Catalog, Cms, Common, Configuration, Customers, Directory, Discounts, FilterLevels, Gdpr, Localization, Logging, Media, Menus, Messages, Orders, Payments, PriceLists, Reminders, ScheduleTasks, Security, Seo, Shipping, Stores, Tax, Topics, Translation, Vendors

## Appendix B — Service Layer Reference

Key service areas in `Nop.Services/` (182 service files):

Affiliates, ArtificialIntelligence, Attributes, Blogs, Caching, Catalog, Common, Configuration, Customers, Directory, Discounts, ExportImport, FilterLevels, Forums (via plugin), Gdpr, Installation, Localization, Logging, Media, Menus, Messages, Orders, Payments, Plugins, PriceLists, Reminders, ScheduleTasks, Security, Seo, Shipping, Stores, Tax, Topics, Vendors

## Appendix C — Controller Inventory

**Storefront controllers (23):** BackInStockSubscription, Blog, Catalog, Checkout, Common, Country, Customer, Download, Error, Home, Install, KeepAlive, Newsletter, Order, PrivateMessages, Product, Profile, ReturnRequest, ScheduleTask, ShoppingCart, Topic, Vendor

**Admin controllers (63):** ActivityLog, AddressAttribute, Affiliate, ArtificialIntelligence, Authentication, Blog, Campaign, Category, CheckoutAttribute, Common, ContactFormAttribute, Country, Currency, Customer, CustomerAttribute, CustomerRole, Discount, Download, ElFinder, EmailAccount, FilterLevelValue, GiftCard, Home, Language, Log, Manufacturer, Measure, Menu, MessageTemplate, NewsLetterSubscription, NewsLetterSubscriptionType, OnlineCustomer, Order, Payment, Picture, Plugin, Preferences, PriceList, Product, ProductAttribute, ProductReview, QueuedEmail, RecurringPayment, Reminder, Report, ReturnRequest, ReviewType, ScheduleTask, SearchComplete, Security, Setting, Shipment (in OrderController), Shipping, ShoppingCart, Sms, SpecificationAttribute, Store, Tax, Template, Topic, Vendor, VendorAttribute, Widget

---

*Document generated from nopCommerce open-source codebase analysis. Version reflects installed platform target (net10.0) and built-in plugin versions (~5.00.x).*
