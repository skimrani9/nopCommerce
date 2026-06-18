# nopCommerce — System Personas, Roles, Dependencies & Restrictions

**Version:** 1.0  
**Source:** Codebase analysis (`Nop.Core`, `Nop.Services`, `DefaultPermissionConfigManager.cs`, `InstallRequiredData.cs`)  
**Related docs:** [nopCommerce-PRD.md](./nopCommerce-PRD.md) · [E2E-SCENARIOS.md](./E2E-SCENARIOS.md)

---

## 1. Terminology

nopCommerce does not use ASP.NET Identity roles directly. Access is modeled through **Customer** records assigned to one or more **CustomerRole** entities. Permissions (ACL) are mapped to roles, not to individual users.

| Concept | Meaning |
|---------|---------|
| **Persona** | Business actor (Guest shopper, Registered customer, Admin, Vendor) — how we describe users in tests and requirements |
| **CustomerRole** | Database role with `SystemName` (e.g. `Registered`, `Administrators`) |
| **Customer account** | A `Customer` entity; may hold multiple roles simultaneously |
| **Permission (ACL)** | Granular capability (e.g. `Orders.OrdersView`) assigned to roles via `PermissionRecordCustomerRoleMapping` |
| **System account** | Built-in non-human customer used by crawlers or background tasks |

**Important:** A single customer can belong to **multiple roles**. Permissions are **unioned** — if any assigned role grants a permission, the customer is authorized (`PermissionService.AuthorizeAsync`).

---

## 2. Persona Summary Table

| Persona | Primary Role(s) | Auth Required | Admin Panel | Storefront | Created How |
|---------|-------------------|---------------|-------------|------------|-------------|
| **Guest** | `Guests` | No | No | Yes (limited) | Auto on first visit (anonymous session) |
| **Registered Customer** | `Registered` | Yes (login) | No* | Yes (full account) | Registration, or promoted from Guest |
| **Administrator** | `Administrators` + `Registered` | Yes | Yes (full by default) | Yes | Install wizard admin user |
| **Vendor (storefront)** | `Registered` (+ optional `Vendors`) | Yes | No* | Yes (vendor pages + profile) | Apply at `/vendor/apply` |
| **Vendor (admin)** | `Registered` + `Vendors` | Yes | Yes (scoped) | Yes | Admin assigns `Vendors` role + activates vendor |
| **Search Engine (system)** | `Guests` | N/A | No | Internal only | Install (built-in) |
| **Background Task (system)** | `Guests` | N/A | No | Internal only | Install (built-in) |

\* Admin panel access requires `Security.AccessAdminPanel` permission. `Registered` alone does **not** include this permission.

---

## 3. System Customer Roles

All four roles are created at install with `IsSystemRole = true` and `Active = true`. System roles **cannot be deleted** from admin.

Source: `NopCustomerDefaults.cs`, `InstallRequiredData.InstallCustomersAndUsersAsync()`

### 3.1 Guests

| Property | Value |
|----------|-------|
| **Display name** | Guests |
| **SystemName** | `Guests` |
| **IsSystemRole** | true |
| **Default permissions** | All **Public store** permissions (see §6) |

**Persona behavior:**
- Anonymous visitor; auto-created customer record per browser session/cookie
- Can browse catalog, use cart (if permitted), checkout as guest (if enabled)
- Cannot access My Account, order history, wishlist (customer routes), or admin
- Removed from this role when user completes registration

**Restrictions:**
- No saved addresses in account (must enter at checkout)
- No order history page (guest orders tied to email/session)
- Wishlist custom lists require registered customer (`/customercart/` gate)
- Product reviews require login unless `AllowAnonymousUsersToReviewProduct` is enabled
- Back-in-stock subscriptions require registered customer
- Private messages disabled by default (`PrivateMessageSettings.AllowPrivateMessages = false`)

**Cleanup dependency:** `DeleteGuestsTask` removes inactive guest records older than `CustomerSettings.DeleteGuestTaskOlderThanMinutes` (default: 1440 min / 24 hours).

---

### 3.2 Registered

| Property | Value |
|----------|-------|
| **Display name** | Registered |
| **SystemName** | `Registered` |
| **IsSystemRole** | true |
| **Default permissions** | All **Public store** permissions + `Security.EnableMultiFactorAuthentication` |

**Persona behavior:**
- Authenticated shopper with My Account access
- Assigned automatically on successful registration (`CustomerRegistrationService`)
- Guest role is **removed** upon registration

**Gains over Guest:**
- `/customer/info`, `/customer/addresses`, `/order/history`
- Return requests, downloadable products, reward points, GDPR tools
- Persistent wishlists, password change, profile edit
- Can apply for vendor account (`/vendor/apply`)

**Restrictions:**
- No admin panel unless additionally granted `Administrators` or `Vendors` role with admin permissions
- Account must be `Active = true` to login (except admin-approval flow)
- Registration type controls activation (see §7)

**Role-level optional attributes** (configured per role in admin):
- `FreeShipping` — free shipping on all orders
- `TaxExempt` — no tax calculated (also `Customer.IsTaxExempt` on account)
- `EnablePasswordLifetime` — force password change after `CustomerSettings.PasswordLifetime` days
- `OverrideTaxDisplayType` — custom incl/excl tax display
- `PurchasedWithProductId` — auto-assign role when specific product purchased

---

### 3.3 Administrators

| Property | Value |
|----------|-------|
| **Display name** | Administrators |
| **SystemName** | `Administrators` |
| **IsSystemRole** | true |
| **Default permissions** | **All** ACL permissions (admin, public store, security) |

**Persona behavior:**
- Full store operator; access to `/admin`
- Install admin user receives **both** `Administrators` and `Registered` roles
- Can impersonate customers (`Customers.CustomersImpersonation`)
- Only role with `PublicStore.AccessClosedStore` by default — can browse storefront when store is closed

**Restrictions:**
- Cannot apply for vendor account while admin (`VendorController` blocks with `Vendors.ApplyAccount.IsAdmin`)
- Subject to optional admin IP allowlist (`SecuritySettings.AdminAreaAllowedIpAddresses`)
- Subject to MFA if `MultiFactorAuthenticationSettings.ForceMultifactorAuthentication` or per-user MFA enabled
- Individual permissions can be revoked by creating custom roles (best practice: don't strip `Administrators` role permissions in production)

---

### 3.4 Vendors

| Property | Value |
|----------|-------|
| **Display name** | Vendors |
| **SystemName** | `Vendors` |
| **IsSystemRole** | true |
| **Default permissions** | Subset of admin + `Security.AccessAdminPanel` (see §5) |

**Persona behavior:**
- Marketplace seller operating in **scoped admin area**
- Customer must have `Customer.VendorId` linked to a `Vendor` entity
- Admin must **manually assign** `Vendors` role after application (not automatic on apply)

**Admin panel scope (vendor sees only own data):**
- Products, orders, shipments — filtered by `VendorId` via `WorkContext.GetCurrentVendorAsync()`
- Discounts — vendor-scoped
- Reports — low stock, bestsellers, never purchased (vendor-filtered)
- **Cannot access:** Categories, manufacturers, customers, settings, plugins, tax/shipping config, gift cards, return requests (admin-only by default), content management, system tasks

**Storefront behavior:**
- Public vendor page at vendor SEO URL (when vendor `Active = true`)
- Profile edit at `/vendor/info` only if `VendorSettings.AllowVendorsToEditInfo = true` (default: **false** at install)

**Restrictions:**
- Vendor entity created on application defaults to **`Active = false`** — not visible on storefront until admin activates
- `VendorSettings.MaximumProductNumber` caps products per vendor (0 = unlimited at install)
- Cannot apply for vendor if already admin
- Must be registered customer to apply
- Does **not** receive Public store ACL permissions by default — vendor users should also hold `Registered` role to shop

---

## 4. System Accounts (Non-Persona)

Built-in customer records used internally; not for E2E user simulation.

| Account | SystemName | Email | Role | Purpose |
|---------|------------|-------|------|---------|
| Search Engine | `SearchEngine` | `builtin@search_engine_record.com` | Guests | Identifies crawler/bot requests |
| Background Task | `BackgroundTask` | `builtin@background-task-record.com` | Guests | Work context for scheduled tasks |

Properties: `IsSystemAccount = true`, `Active = true`. These should not be deleted or used as test login accounts.

---

## 5. Default Admin Permissions by Role

Source: `DefaultPermissionConfigManager.cs` — permissions assigned at install / permission sync.

### 5.1 Administrators — Full Access

Administrators receive **every** permission including:

- All **Customers**, **Orders**, **Reports**, **Catalog**, **Promotions**, **ContentManagement**, **Configuration**, **System** permissions
- **Security:** `AccessAdminPanel`, `EnableMultiFactorAuthentication`
- **PublicStore:** all five permissions including `AccessClosedStore`

### 5.2 Vendors — Scoped Admin Access

| Category | Granted to Vendors | NOT granted (Admin only) |
|----------|-------------------|--------------------------|
| **Security** | Access admin panel | Enable MFA (Registered + Admin only) |
| **Orders** | View/create/edit orders, shipments, import/export | Return requests, recurring payments, gift cards, current carts |
| **Reports** | Low stock, bestsellers, never purchased | Sales summary, country sales, customer reports |
| **Catalog** | Products, reviews, tags, filter levels, attributes, price lists | Categories, manufacturers, specification attributes, checkout attributes |
| **Promotions** | Discounts view/create | Affiliates, newsletter, campaigns, reminders |
| **Content** | — | Topics, blog, menus, message templates |
| **Configuration** | — | All settings, plugins, tax, shipping, stores, ACL |
| **System** | — | Logs, queue, maintenance, schedule tasks |
| **Public store** | — | Not assigned by default |

### 5.3 Registered & Guests — Storefront Only

Both receive **Public store** permissions only:

| Permission | System Name | Guests | Registered |
|------------|-------------|--------|------------|
| Display prices | `PublicStore.DisplayPrices` | Yes | Yes |
| Enable shopping cart | `PublicStore.EnableShoppingCart` | Yes | Yes |
| Enable wishlist | `PublicStore.EnableWishlist` | Yes | Yes |
| Allow navigation | `PublicStore.PublicStoreAllowNavigation` | Yes | Yes |
| Access closed store | `PublicStore.AccessClosedStore` | **No** | **No** |

Removing any of these permissions from a role blocks that capability even if global settings allow it.

---

## 6. Persona Dependencies & Prerequisites

This section maps **what must be true** before a persona can perform an action.

### 6.1 Guest → Checkout

```
Guest session (Guests role)
  └── Cart has items
  └── OrderSettings.AnonymousCheckoutAllowed = true   [default: true]
  └── OrderSettings.CheckoutDisabled = false
  └── Cart subtotal ≥ MinOrderSubtotalAmount           [default: 0]
  └── Cart total ≥ MinOrderTotalAmount                 [default: 0]
  └── PublicStore.EnableShoppingCart permission
  └── Payment/shipping methods available for billing country
```

If `AnonymousCheckoutAllowed = false`, guest must register/login first.

### 6.2 Guest → Registered Customer

```
Guest or new customer record
  └── CustomerSettings.UserRegistrationType ≠ Disabled
  └── Valid registration form (email, password, required fields)
  └── Registration outcome depends on UserRegistrationType:
        Standard        → Active immediately, Registered role assigned, Guests role removed
        EmailValidation → Active after email link (/customer/accountactivation/{token})
        AdminApproval   → Active after admin sets Active = true
        Disabled        → Registration blocked
  └── On success: Registered role added, Guests role removed
```

### 6.3 Registered → Vendor (Application)

```
Registered customer (NOT admin)
  └── VendorSettings.AllowCustomersToApplyForVendorAccount = true   [default: true]
  └── Valid application form at /vendor/apply
  └── Creates Vendor record (Active = false by default)
  └── Sets Customer.VendorId = new vendor ID
  └── Does NOT auto-assign Vendors role
  └── Admin notified via workflow email
```

**Admin follow-up required for full vendor persona:**

```
Admin actions:
  1. Set Vendor.Active = true          → vendor visible on storefront
  2. Assign Vendors role to customer   → vendor admin panel access
  3. (Recommended) Keep Registered role → storefront shopping permissions
```

### 6.4 Administrator → Admin Panel

```
Customer with Administrators role
  └── Customer.Active = true
  └── Permission Security.AccessAdminPanel (granted by default to Administrators)
  └── Optional: IP in SecuritySettings.AdminAreaAllowedIpAddresses (if configured)
  └── Optional: MFA completed if ForceMultifactorAuthentication or user MFA enabled
  └── Login at /admin/login or /login with admin credentials
```

### 6.5 Administrator → Impersonate Customer

```
Administrators role
  └── Permission Customers.CustomersImpersonation
  └── Target customer exists and is not deleted
  └── Impersonation sets ImpersonatedCustomerId generic attribute on admin session
  └── Logout restores admin session
```

### 6.6 Role + Entity ACL (Catalog Restrictions)

Beyond role permissions, catalog entities support **ACL** (`SubjectToAcl` on products, categories, manufacturers):

```
Customer can view entity IF:
  └── Entity.SubjectToAcl = false  OR
  └── Customer has at least one role listed in entity ACL records
```

Similarly **store mapping** (`LimitedToStores`) restricts visibility to specific stores.

Default install: `CatalogSettings.IgnoreAcl = true` and `IgnoreStoreLimitations = true` (performance defaults — ACL not enforced until changed).

---

## 7. Registration & Account State Restrictions

### 7.1 UserRegistrationType (`CustomerSettings`)

| Type | Value | Active on register | Can login immediately |
|------|-------|-------------------|----------------------|
| Standard | 1 | Yes | Yes |
| EmailValidation | 2 | No (until email confirmed) | No (until confirmed) |
| AdminApproval | 3 | No (until admin approves) | No (until approved) |
| Disabled | 4 | N/A | Registration blocked |

### 7.2 Login Restrictions (`CustomerRegistrationService`, `CustomerService`)

| Condition | Result |
|-----------|--------|
| Wrong password | `CustomerLoginResults.WrongPassword`; increments `FailedLoginAttempts` |
| `FailedPasswordAllowedAttempts` exceeded | Account locked until `CannotLoginUntilDateUtc` |
| `Customer.Active = false` | Login denied |
| `Customer.Deleted = true` | Login denied |
| Not in `Registered` role | `CustomerLoginResults.NotRegistered` |
| MFA enabled, TOTP not verified | Redirect to `/multi-factor-verification/` |

### 7.3 Password Policy (defaults at install)

| Setting | Default | Restriction |
|---------|---------|-------------|
| `PasswordMinLength` | 6 | Minimum password length |
| `PasswordMaxLength` | 64 | Maximum password length |
| `PasswordRequireDigit/Lowercase/Uppercase/NonAlphanumeric` | all false | Optional complexity |
| `PasswordLifetime` | 90 days | With role `EnablePasswordLifetime` |
| `PasswordRecoveryLinkDaysValid` | 7 days | Recovery token expiry |
| `UnduplicatedPasswordsNumber` | 4 | Cannot reuse last N passwords |

---

## 8. Storefront Feature Restrictions by Persona

| Feature | Guest | Registered | Admin | Vendor |
|---------|-------|------------|-------|--------|
| Browse catalog | Yes* | Yes* | Yes | Yes* |
| Shopping cart | Yes† | Yes† | Yes† | Yes† |
| Wishlist (default) | Limited | Yes† | Yes† | Yes† |
| Anonymous checkout | Yes‡ | N/A | Yes‡ | Yes‡ |
| My Account | No | Yes | Yes | Yes |
| Order history | No | Yes (own) | Yes (own) | Yes (own) |
| Product reviews (submit) | No§ | Yes | Yes | Yes |
| Return requests | No | Yes | Yes | Yes |
| Downloadable products | No | Yes | Yes | Yes |
| Reward points | No | Yes | Yes | Yes |
| Private messages | No | No¶ | No¶ | No¶ |
| Vendor apply | No | Yes | **Blocked** | Already vendor |
| Vendor profile edit | No | No | No | Yes** |
| Admin panel | No | No | Yes | Yes (scoped) |
| Store closed bypass | No | No | Yes | No |

\* Subject to ACL, store mapping, published/deleted state  
† Requires `PublicStore.EnableShoppingCart` / `EnableWishlist` permission on role  
‡ Requires `OrderSettings.AnonymousCheckoutAllowed`  
§ Unless `CatalogSettings.AllowAnonymousUsersToReviewProduct`  
¶ Default `PrivateMessageSettings.AllowPrivateMessages = false`  
\** Requires `VendorSettings.AllowVendorsToEditInfo = true` and linked vendor

---

## 9. Admin Panel Restrictions by Persona

| Area | Administrator | Vendor | Registered/Guest |
|------|-----------------|--------|------------------|
| Dashboard | Full | Limited widgets | Denied |
| Catalog — Products | Full | Own vendor products only | Denied |
| Catalog — Categories | Full | Denied | Denied |
| Orders | Full | Own vendor orders only | Denied |
| Shipments | Full | Own vendor shipments | Denied |
| Customers | Full | Denied | Denied |
| Promotions — Discounts | Full | Own vendor discounts | Denied |
| Configuration / Settings | Full | Denied | Denied |
| Plugins | Full | Denied | Denied |
| Reports — Sales summary | Full | Denied | Denied |
| Reports — Low stock | Full | Vendor products only | Denied |
| System / Schedule tasks | Full | Denied | Denied |
| ACL / Permissions | Full | Denied | Denied |

Authorization enforced via `[CheckPermission]` / `[AuthorizeAdmin]` attributes on admin controllers referencing `StandardPermission` constants.

---

## 10. Install Default Accounts (Test Data Reference)

Created by `InstallRequiredData.InstallCustomersAndUsersAsync()`:

| Account | Email | Roles | Password | Notes |
|---------|-------|-------|----------|-------|
| **Admin** | From install wizard (`AdminEmail`) | `Administrators`, `Registered` | From install wizard | Primary E2E admin persona |
| **SearchEngine** | `builtin@search_engine_record.com` | `Guests` | None | System — do not use for tests |
| **BackgroundTask** | `builtin@background-task-record.com` | `Guests` | None | System — do not use for tests |

When sample data is installed, additional customers are created from sample JSON with configurable `CustomerRoleSystemNames` (typically `Registered` only).

---

## 11. Custom Roles

Admins can create **custom customer roles** (non-system) via `/admin/customerrole/list`:

- Custom roles can be assigned any subset of ACL permissions
- Used for limited admin users (e.g. "Order Manager" with only `Orders.*` permissions)
- Can be used as discount requirements (`DiscountRequirement.MustBeAssignedToCustomerRole` plugin)
- `PurchasedWithProductId` enables automatic role assignment on product purchase
- System roles (`IsSystemRole = true`) cannot be deleted

**E2E dependency:** Tests for ACL denial must create a custom role, assign limited permissions, create a user with that role only (no `Administrators`).

---

## 12. Multi-Role Combinations (Common Patterns)

| Combination | Use Case |
|-------------|----------|
| `Guests` only | Anonymous browser session |
| `Registered` only | Standard shopper |
| `Administrators` + `Registered` | Store admin (install default) — can shop and access admin |
| `Registered` + `Vendors` | Marketplace seller with storefront + scoped admin |
| `Registered` + custom role | Limited admin or special pricing via price lists |
| `Guests` + `Registered` | **Invalid after registration** — Guests removed on register |

**Permission evaluation:** Union across all active roles. Admin with `Administrators` + `Registered` has full admin + all public store permissions.

---

## 13. Plugin-Added Roles & Permissions

Plugins can register additional permissions via `IPermissionConfigManager`:

| Plugin | Permission | Default Role |
|--------|------------|--------------|
| Misc.Forums | Forum admin/moderation permissions | Administrators |
| Misc.News | News management | Administrators |
| Misc.Polls | Polls management | Administrators |
| Misc.RFQ | `Rfq.AdminAccess`, `Rfq.Access` | Admin / Registered |

Always verify plugin permissions when testing plugin features — they are not in core `StandardPermission`.

---

## 14. E2E Test Persona Matrix (Recommended Test Users)

| Test User ID | Persona | Roles | Pre-setup Required |
|--------------|---------|-------|-------------------|
| `guest_session` | Guest | `Guests` (auto) | Clear cookies / new browser |
| `customer_standard` | Registered | `Registered` | Register or create in admin |
| `customer_inactive` | Blocked | `Registered`, `Active=false` | Admin sets inactive |
| `admin_full` | Administrator | `Administrators`, `Registered` | Install admin credentials |
| `admin_limited` | Limited admin | Custom role only | Create role + user in admin |
| `vendor_storefront` | Vendor applicant | `Registered`, `VendorId` set, vendor `Active=true` | Apply + admin activate (no Vendors role) |
| `vendor_admin` | Vendor operator | `Registered`, `Vendors`, `VendorId` set | Apply + admin activate + assign Vendors role |
| `vendor_pending` | Pending vendor | `Registered`, `VendorId` set, vendor `Active=false` | Apply only — storefront vendor page hidden |

---

## 15. Key Source Files

| Topic | File |
|-------|------|
| Role system names | `src/Libraries/Nop.Core/Domain/Customers/NopCustomerDefaults.cs` |
| Role entity attributes | `src/Libraries/Nop.Core/Domain/Customers/CustomerRole.cs` |
| Role checks (IsGuest/IsAdmin/IsVendor) | `src/Libraries/Nop.Services/Customers/CustomerService.cs` |
| Registration role assignment | `src/Libraries/Nop.Services/Customers/CustomerRegistrationService.cs` |
| Default permission → role mapping | `src/Libraries/Nop.Services/Security/DefaultPermissionConfigManager.cs` |
| Permission constants | `src/Libraries/Nop.Services/Security/StandardPermission.cs` |
| Permission authorization logic | `src/Libraries/Nop.Services/Security/PermissionService.cs` |
| Install roles & admin user | `src/Libraries/Nop.Services/Installation/InstallRequiredData.cs` |
| Vendor application flow | `src/Presentation/Nop.Web/Controllers/VendorController.cs` |
| Vendor settings | `src/Libraries/Nop.Core/Domain/Vendors/VendorSettings.cs` |
| Customer settings defaults | `InstallRequiredData.cs` → `CustomerSettings` |
| Order/checkout settings | `InstallRequiredData.cs` → `OrderSettings` |
| Entity ACL | `src/Libraries/Nop.Services/Security/AclService.cs` |

---

*Document generated from nopCommerce open-source codebase. Default settings reflect fresh install values; admin changes to roles, permissions, or settings override these defaults.*
