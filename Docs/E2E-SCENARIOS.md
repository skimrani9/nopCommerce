# nopCommerce — E2E Automation Scenarios

**Framework:** Selenium + Serenity BDD + TestNG  
**Source PRD:** nopCommerce-PRD.md  
**Total Modules:** 50  
**Purpose:** Master scenario registry for E2E automation script generation

## Scenario Summary Table

| # | Module | Scenarios | Smoke | Priority |
|---|--------|-----------|-------|----------|
| 1 | Homepage & Navigation | 6 | 2 | High |
| 2 | Product Catalog & Search | 6 | 2 | High |
| 3 | Product Detail Page | 6 | 2 | High |
| 4 | Shopping Cart | 6 | 3 | High |
| 5 | Wishlist | 4 | 1 | Medium |
| 6 | Checkout — Guest Flow | 12 | 3 | High |
| 7 | Checkout — Registered Customer Flow | 10 | 2 | High |
| 8 | Checkout — Payment (Manual + Check/Money Order) | 6 | 2 | High |
| 9 | Order Confirmation | 5 | 2 | High |
| 10 | Customer Registration | 6 | 1 | High |
| 11 | Customer Login & Logout | 6 | 2 | High |
| 12 | Password Recovery | 5 | 1 | High |
| 13 | My Account — Profile | 4 | 0 | Medium |
| 14 | My Account — Addresses | 6 | 1 | High |
| 15 | My Account — Order History | 6 | 1 | High |
| 16 | My Account — Returns | 4 | 0 | Medium |
| 17 | My Account — Downloads | 4 | 0 | Medium |
| 18 | My Account — Reward Points | 4 | 0 | Medium |
| 19 | Product Reviews & Ratings | 4 | 0 | Medium |
| 20 | Compare Products | 3 | 0 | Low |
| 21 | Recently Viewed Products | 3 | 0 | Low |
| 22 | Newsletter Subscription | 4 | 0 | Medium |
| 23 | Contact Us | 4 | 0 | Medium |
| 24 | Back-in-Stock Subscription | 3 | 0 | Low |
| 25 | Gift Cards (purchase + redeem) | 5 | 1 | Medium |
| 26 | Vendor Application & Profile | 4 | 0 | Medium |
| 27 | Blog | 3 | 0 | Low |
| 28 | CMS Topics / Static Pages | 4 | 0 | Medium |
| 29 | Admin Login & Security | 6 | 2 | High |
| 30 | Admin Dashboard | 4 | 1 | Medium |
| 31 | Product Management (CRUD + attributes + images) | 6 | 2 | High |
| 32 | Category Management | 6 | 1 | High |
| 33 | Manufacturer Management | 4 | 0 | Medium |
| 34 | Order Management (view + status change + refund) | 6 | 2 | High |
| 35 | Shipment Management | 6 | 1 | High |
| 36 | Customer Management (CRUD + roles + impersonation) | 6 | 1 | High |
| 37 | Discount & Coupon Management | 6 | 2 | High |
| 38 | Tax Configuration | 5 | 1 | High |
| 39 | Shipping Configuration | 5 | 1 | High |
| 40 | Payment Method Configuration | 5 | 1 | High |
| 41 | Store Configuration & Multi-store | 4 | 0 | Medium |
| 42 | Language & Localization | 4 | 0 | Medium |
| 43 | Currency Management | 4 | 0 | Medium |
| 44 | CMS Topics Admin | 4 | 0 | Medium |
| 45 | Email & Message Templates | 4 | 0 | Medium |
| 46 | Plugin Management | 4 | 0 | Medium |
| 47 | Reports | 4 | 0 | Medium |
| 48 | Import / Export (Products) | 4 | 0 | Medium |
| 49 | ACL & Role Permissions | 4 | 0 | Medium |
| 50 | Scheduled Tasks | 3 | 0 | Low |
| **TOTAL** | **50 modules** | **247** | **39** | — |

---

### MODULE: Homepage & Navigation
**Base URL:** `/`  
**Priority:** High  
**User Role(s):** Guest | Customer | Admin

#### Scenario 1: Homepage loads successfully
**Given:** The store is open and the database is installed  
**When:** A guest navigates to `/`  
**Then:** The homepage renders with header, footer, and main content widget zones visible  
**Test Data:** N/A  
**Tags:** @smoke @regression @homepage @guest

#### Scenario 2: Switch storefront language
**Given:** At least two languages are enabled in admin  
**When:** The user selects a different language via `/changelanguage/{langid}`  
**Then:** Page content reloads in the selected language and the language selector reflects the new choice  
**Test Data:** Language ID for non-default language (e.g. langid=2)  
**Tags:** @smoke @regression @homepage @guest @requires-data

#### Scenario 3: Switch display currency
**Given:** Multiple currencies are configured with exchange rates  
**When:** The user selects a secondary currency via `/changecurrency/{customercurrency}`  
**Then:** Product prices on the current page display in the selected currency  
**Test Data:** Secondary currency ID (e.g. customercurrency=2)  
**Tags:** @regression @homepage @guest @requires-data

#### Scenario 4: Accept EU cookie law consent
**Given:** EU cookie law is enabled in store settings  
**When:** The guest clicks the cookie consent accept button (EuCookieLawAccept AJAX)  
**Then:** The cookie banner is dismissed and consent is stored for the session  
**Test Data:** N/A  
**Tags:** @regression @homepage @guest

#### Scenario 5: View HTML sitemap
**Given:** Sitemap is enabled in SEO settings  
**When:** The user navigates to `/sitemap`  
**Then:** A hierarchical list of categories, products, and topics is displayed  
**Test Data:** N/A  
**Tags:** @regression @homepage @guest

#### Scenario 6: Store closed page displayed when store is disabled
**Given:** Admin has enabled "Store closed" in General settings  
**When:** A guest navigates to `/`  
**Then:** The `/storeclosed` page is shown instead of the normal homepage  
**Test Data:** StoreInformationSettings.StoreClosed = true  
**Tags:** @regression @homepage @guest @requires-data

---

### MODULE: Product Catalog & Search
**Base URL:** `/search/`, `/newproducts/`, category SEO URLs  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: Browse category product listing
**Given:** A published category exists with at least one published product  
**When:** The user navigates to the category SEO URL (e.g. `/computers`)  
**Then:** Category name, product grid, sorting controls, and paging are displayed  
**Test Data:** Category: "Computers"; Product: "Build Your Own Computer"  
**Tags:** @smoke @regression @catalog @guest @requires-data

#### Scenario 2: Search products by keyword
**Given:** Product search is enabled and products exist matching the term  
**When:** The user submits a search for "laptop" on `/search/`  
**Then:** Search results page lists matching products with count and filters  
**Test Data:** Search term: "laptop"  
**Tags:** @smoke @regression @catalog @guest @requires-data

#### Scenario 3: Search autocomplete suggests products
**Given:** `ProductSearchAutoCompleteEnabled` is true and matching products exist  
**When:** The user types "comp" in the search box triggering `catalog/searchtermautocomplete`  
**Then:** A dropdown shows product name suggestions before form submission  
**Test Data:** Partial term: "comp"  
**Tags:** @regression @catalog @guest @requires-data

#### Scenario 4: Sort products on category page
**Given:** User is on a category page with multiple products and sorting enabled  
**When:** The user selects "Price: Low to High" from the sort dropdown  
**Then:** Products reorder with lowest price first  
**Test Data:** Category with 3+ products at different prices  
**Tags:** @regression @catalog @guest @requires-data

#### Scenario 5: View new products page
**Given:** At least one product was recently added to the catalog  
**When:** The user navigates to `/newproducts/`  
**Then:** A list of newly added products is displayed with paging  
**Test Data:** Recently created product SKU: "NEW-001"  
**Tags:** @regression @catalog @guest @requires-data

#### Scenario 6: Search returns no results for invalid term
**Given:** Product search is enabled  
**When:** The user searches for "xyznonexistentproduct999" on `/search/`  
**Then:** An empty results message is shown and no products are listed  
**Test Data:** Search term: "xyznonexistentproduct999"  
**Tags:** @regression @catalog @guest

---

### MODULE: Product Detail Page
**Base URL:** Product SEO URL (e.g. `/build-your-own-computer`)  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: View simple product details
**Given:** A published simple product exists with name, price, SKU, and picture  
**When:** The user navigates to the product SEO URL  
**Then:** Product name, price, SKU, add-to-cart button, and description are visible  
**Test Data:** Product: "Build Your Own Computer"; SKU: "COMP_CUST"  
**Tags:** @smoke @regression @product-detail @guest @requires-data

#### Scenario 2: Select product attribute updates price dynamically
**Given:** A product has configurable attributes (e.g. dropdown) affecting price  
**When:** The user selects a different attribute value triggering `ProductDetails_AttributeChange`  
**Then:** Displayed price and SKU update without full page reload  
**Test Data:** Product with RAM attribute options 2GB/4GB/8GB  
**Tags:** @regression @product-detail @guest @requires-data

#### Scenario 3: Add product to cart from detail page
**Given:** Product is in stock and user is on product detail page  
**When:** The user clicks "Add to cart" submitting via `addproducttocart/details/{productId}/1`  
**Then:** Success notification appears and mini cart quantity increments  
**Test Data:** Product ID of in-stock item; quantity: 1  
**Tags:** @smoke @regression @product-detail @guest @requires-data

#### Scenario 4: View out-of-stock product availability message
**Given:** A product has stock quantity of 0 and backorder is disabled  
**When:** The user opens the product detail page  
**Then:** Out-of-stock message is shown and add-to-cart is disabled or shows notify-me  
**Test Data:** Product SKU: "OOS-TEST-001" with ManageInventoryMethod and qty=0  
**Tags:** @regression @product-detail @guest @requires-data

#### Scenario 5: Estimate shipping on product page
**Given:** Shipping is configured and product is shippable  
**When:** The user enters country/state/zip and clicks Estimate on product page  
**Then:** Available shipping options with rates are returned via `Product/EstimateShipping`  
**Test Data:** Country: United States; ZIP: 10001  
**Tags:** @regression @product-detail @guest @requires-data

#### Scenario 6: View grouped product with associated items
**Given:** A grouped product exists with associated child products  
**When:** The user navigates to the grouped product detail page  
**Then:** Associated products are listed with individual add-to-cart controls  
**Test Data:** Grouped product with 2+ associated products  
**Tags:** @regression @product-detail @guest @requires-data

---

### MODULE: Shopping Cart
**Base URL:** `/cart/`  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: View cart with added items
**Given:** At least one product has been added to the shopping cart  
**When:** The user navigates to `/cart/`  
**Then:** Cart line items, quantities, unit prices, subtotal, and checkout button are displayed  
**Test Data:** Product: "Build Your Own Computer"; qty: 1  
**Tags:** @smoke @regression @cart @guest @requires-data

#### Scenario 2: Update item quantity in cart
**Given:** User has a product in cart with quantity 1  
**When:** The user changes quantity to 3 and clicks "Update shopping cart" (`UpdateCart`)  
**Then:** Line total and cart subtotal reflect quantity of 3  
**Test Data:** Product in cart; new quantity: 3  
**Tags:** @regression @cart @guest @requires-data

#### Scenario 3: Remove item from cart
**Given:** User has two distinct products in the cart  
**When:** The user checks "Remove" on one item and clicks "Update shopping cart"  
**Then:** Removed product no longer appears and subtotal is recalculated  
**Test Data:** Two products in cart; remove one by checkbox  
**Tags:** @regression @cart @guest @requires-data

#### Scenario 4: Apply valid discount coupon
**Given:** An active discount with coupon code "SAVE10" exists and cart meets requirements  
**When:** The user enters "SAVE10" and clicks Apply discount coupon code  
**Then:** Discount row appears in totals and order total is reduced  
**Test Data:** Coupon code: SAVE10; cart subtotal ≥ minimum requirement  
**Tags:** @smoke @regression @cart @customer @requires-data

#### Scenario 5: Apply invalid discount coupon shows error
**Given:** User has items in cart  
**When:** The user enters coupon code "INVALID-CODE-XYZ" and clicks Apply  
**Then:** An error message is displayed and no discount is applied  
**Test Data:** Invalid coupon: INVALID-CODE-XYZ  
**Tags:** @regression @cart @guest

#### Scenario 6: Proceed to checkout from cart
**Given:** Cart contains at least one item and checkout is not disabled  
**When:** The user clicks "Checkout" (`StartCheckout`)  
**Then:** User is redirected to `/checkout/` or `/onepagecheckout/` based on settings  
**Test Data:** Non-empty cart  
**Tags:** @smoke @regression @cart @guest @requires-data

---

### MODULE: Wishlist
**Base URL:** `/wishlist/`  
**Priority:** Medium  
**User Role(s):** Customer

#### Scenario 1: Add product to wishlist from detail page
**Given:** Registered customer is logged in and on a product detail page  
**When:** The user clicks "Add to wishlist" via `addproducttocart/details/{productId}/2`  
**Then:** Product is added to default wishlist and confirmation is shown  
**Test Data:** Customer: john.doe@example.com; Product: "Digital Storm VANQUISH 3 Custom PC"  
**Tags:** @smoke @regression @wishlist @customer @requires-data

#### Scenario 2: View wishlist page
**Given:** Customer has at least one item in wishlist  
**When:** The user navigates to `/wishlist/`  
**Then:** Wishlist items with name, price, and "Add to cart" actions are displayed  
**Test Data:** Customer with 1+ wishlist items  
**Tags:** @regression @wishlist @customer @requires-data

#### Scenario 3: Move wishlist item to cart
**Given:** Customer has a product in wishlist  
**When:** The user selects the item and clicks "Add to cart" (`AddItemsToCartFromWishlist`)  
**Then:** Item appears in `/cart/` and remains or is removed from wishlist per settings  
**Test Data:** Wishlist item SKU: "COMP_CUST"  
**Tags:** @regression @wishlist @customer @requires-data

#### Scenario 4: Guest cannot access customer wishlist route
**Given:** User is not authenticated  
**When:** Guest navigates to `/customercart/` (customer cart/wishlist gate)  
**Then:** User is redirected to login page  
**Test Data:** N/A  
**Tags:** @regression @wishlist @guest

---

### MODULE: Checkout — Guest Flow
**Base URL:** `/onepagecheckout/`, `/checkout/`  
**Priority:** High  
**User Role(s):** Guest

#### Scenario 1: Guest enters billing address (OPC step)
**Given:** Guest has items in cart and anonymous checkout is enabled; one-page checkout is enabled  
**When:** Guest fills billing address fields and submits to `checkout/OpcSaveBilling/`  
**Then:** Billing section is saved and shipping section becomes active on OPC page  
**Test Data:** Email: guest.checkout@example.com; First name: Jane; Last name: Smith; Address: 123 Main St; City: New York; ZIP: 10001; Country: United States  
**Tags:** @smoke @regression @checkout @guest @requires-data

#### Scenario 2: Guest enters shipping address (OPC step)
**Given:** Guest completed billing address on OPC checkout  
**When:** Guest fills shipping address and submits to `checkout/OpcSaveShipping/`  
**Then:** Shipping address is saved and shipping method section loads  
**Test Data:** Same as billing or different ship-to address  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 3: Guest selects shipping method (OPC step)
**Given:** Guest completed shipping address; shipping providers are configured  
**When:** Guest selects a shipping option and submits to `checkout/OpcSaveShippingMethod/`  
**Then:** Selected shipping method and rate are saved; payment method section loads  
**Test Data:** Shipping option: "Ground" or "Fixed Rate"  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 4: Guest selects payment method (OPC step)
**Given:** Guest completed shipping method step  
**When:** Guest selects "Check / Money Order" and submits to `checkout/OpcSavePaymentMethod/`  
**Then:** Payment method is saved and confirm section or payment info loads  
**Test Data:** Payment method: Payments.CheckMoneyOrder  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 5: Guest confirms and places order (OPC step)
**Given:** Guest completed all OPC sections; terms accepted if required  
**When:** Guest clicks "Confirm" triggering `checkout/OpcConfirmOrder/`  
**Then:** Order is created and user is redirected to `/checkout/completed/{orderId}`  
**Test Data:** Complete guest checkout data set  
**Tags:** @smoke @regression @checkout @guest @requires-data

#### Scenario 6: Full guest checkout E2E (one-page)
**Given:** Guest has one product in cart; anonymous checkout and OPC enabled  
**When:** Guest completes billing → shipping → shipping method → payment → confirm in single session  
**Then:** Order confirmation page displays order number and order total matches cart total  
**Test Data:** Product: "Build Your Own Computer"; Payment: Check/Money Order; Email: e2e.guest@example.com  
**Tags:** @smoke @regression @checkout @guest @requires-data

#### Scenario 7: Guest checkout via multi-step billing address
**Given:** One-page checkout is disabled; guest has items in cart  
**When:** Guest navigates to `/checkout/billingaddress` and submits new billing address  
**Then:** Guest is redirected to `/checkout/shippingaddress` or next step  
**Test Data:** Guest billing address (US)  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 8: Guest checkout multi-step shipping method selection
**Given:** Guest completed billing and shipping address in multi-step checkout  
**When:** Guest selects shipping method on `/checkout/shippingmethod` and submits  
**Then:** Guest proceeds to `/checkout/paymentmethod` with shipping fee applied  
**Test Data:** Shipping method: Fixed rate  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 9: Guest checkout multi-step order confirm
**Given:** Guest completed payment method step in multi-step checkout  
**When:** Guest reviews order on `/checkout/confirm` and clicks Confirm order (`ConfirmOrder`)  
**Then:** Order is placed and confirmation page is shown  
**Test Data:** Check/Money Order payment  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 10: Guest blocked when anonymous checkout disabled
**Given:** `AnonymousCheckoutAllowed` is false and user is not logged in  
**When:** Guest clicks checkout from `/cart/`  
**Then:** User is redirected to `/login/` or `/login/checkoutasguest` with checkout blocked message  
**Test Data:** OrderSettings.AnonymousCheckoutAllowed = false  
**Tags:** @regression @checkout @guest @requires-data

#### Scenario 11: Checkout blocked when cart is empty
**Given:** Shopping cart has no items  
**When:** User navigates directly to `/checkout/`  
**Then:** User is redirected to `/cart/` with empty cart message  
**Test Data:** Empty cart  
**Tags:** @regression @checkout @guest

#### Scenario 12: Checkout blocked when below minimum order subtotal
**Given:** `MinOrderSubtotalAmount` is set to 100.00 and cart subtotal is 25.00  
**When:** User attempts to start checkout  
**Then:** Warning message is displayed and checkout does not proceed  
**Test Data:** MinOrderSubtotalAmount: 100; cart value: 25  
**Tags:** @regression @checkout @guest @requires-data

---

### MODULE: Checkout — Registered Customer Flow
**Base URL:** `/onepagecheckout/`, `/checkout/`  
**Priority:** High  
**User Role(s):** Customer

#### Scenario 1: Registered customer selects saved billing address (OPC)
**Given:** Customer is logged in with a saved billing address and items in cart  
**When:** Customer selects existing billing address on OPC and submits `checkout/OpcSaveBilling/`  
**Then:** Billing address is applied and shipping section loads  
**Test Data:** Customer: john.doe@example.com; saved address ID  
**Tags:** @smoke @regression @checkout @customer @requires-data

#### Scenario 2: Registered customer selects saved shipping address (OPC)
**Given:** Customer completed billing step with "Ship to same address" unchecked  
**When:** Customer selects saved shipping address via `checkout/OpcSaveShipping/`  
**Then:** Shipping methods load for selected address  
**Test Data:** Customer with 2+ saved addresses  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 3: Registered customer full OPC checkout E2E
**Given:** Logged-in customer has product in cart and saved addresses exist  
**When:** Customer completes all OPC steps using saved addresses and Check/Money Order  
**Then:** Order is placed under customer account and visible in `/order/history`  
**Test Data:** Customer: john.doe@example.com; Product in cart  
**Tags:** @smoke @regression @checkout @customer @requires-data

#### Scenario 4: Multi-step checkout with new billing address
**Given:** One-page checkout disabled; customer logged in  
**When:** Customer enters new billing address on `/checkout/billingaddress` (`NewBillingAddress`)  
**Then:** New address is saved and customer advances to shipping step  
**Test Data:** New address: 456 Oak Ave, Los Angeles, CA 90001  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 5: Multi-step select existing shipping address
**Given:** Customer on multi-step checkout billing completed  
**When:** Customer selects existing address on `/checkout/selectshippingaddress`  
**Then:** Shipping method step loads with selected address applied  
**Test Data:** Saved shipping address ID  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 6: Apply reward points at checkout payment step
**Given:** Customer has reward points balance ≥ redemption minimum; reward points enabled  
**When:** Customer checks "Use reward points" on payment method step (`OpcSavePaymentMethod`)  
**Then:** Order total is reduced by points value and points deduction is recorded  
**Test Data:** Customer with 100+ reward points; cart total $50  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 7: Checkout redirects unauthenticated user to login
**Given:** Anonymous checkout disabled; user not logged in; cart has items  
**When:** User clicks checkout  
**Then:** User is redirected to `/login/` with return URL to checkout  
**Test Data:** AnonymousCheckoutAllowed = false  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 8: Customer edits billing address during OPC (AJAX)
**Given:** Customer on OPC with billing address selected  
**When:** Customer edits address fields and saves via `checkout/SaveEditBillingAddress`  
**Then:** Updated address is reflected in checkout summary without losing cart  
**Test Data:** Updated city: Chicago  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 9: Customer deletes shipping address during checkout
**Given:** Customer has multiple shipping addresses and is on OPC shipping step  
**When:** Customer deletes one address via `checkout/DeleteEditShippingAddress`  
**Then:** Address is removed from selection list and remaining addresses are available  
**Test Data:** Deletable secondary shipping address ID  
**Tags:** @regression @checkout @customer @requires-data

#### Scenario 10: Ship to same address skips separate shipping step
**Given:** Customer on OPC with "Ship to same address" checked  
**When:** Customer saves billing via `checkout/OpcSaveBilling/`  
**Then:** Shipping address is auto-populated and shipping method section loads directly  
**Test Data:** ShipToSameAddress = true  
**Tags:** @regression @checkout @customer @requires-data

---

### MODULE: Checkout — Payment (Manual + Check/Money Order)
**Base URL:** `/checkout/paymentinfo`, `checkout/OpcSavePaymentInfo/`  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: Complete checkout with Check / Money Order
**Given:** Check/Money Order payment plugin is active; user at payment step  
**When:** User selects Check/Money Order and confirms order  
**Then:** Order is created with PaymentStatus = Pending and PaymentMethodSystemName = Payments.CheckMoneyOrder  
**Test Data:** Payment method: Check / Money Order  
**Tags:** @smoke @regression @checkout @payment @guest @requires-data

#### Scenario 2: Complete checkout with Manual (Credit Card) payment
**Given:** Manual payment plugin is active and configured to store card info  
**When:** User selects Credit Card, enters card details on `/checkout/paymentinfo`, and confirms  
**Then:** Order is placed and card details are stored encrypted on order (`OpcSavePaymentInfo` / `EnterPaymentInfo`)  
**Test Data:** Card type: Visa; Card number: 4111111111111111; Expiry: 12/2028; CVV: 123; Name: Test User  
**Tags:** @smoke @regression @checkout @payment @customer @requires-data

#### Scenario 3: Manual payment rejects invalid card number
**Given:** User selected Manual credit card payment on checkout  
**When:** User enters invalid card number "1234" and submits payment info  
**Then:** Validation error is displayed and order is not placed  
**Test Data:** Invalid card: 1234  
**Tags:** @regression @checkout @payment @guest

#### Scenario 4: Payment method not available for customer country
**Given:** Manual payment is restricted to United States only; billing country is Germany  
**When:** User reaches payment method step  
**Then:** Manual payment is not listed as available option  
**Test Data:** Billing country: Germany; restriction: US only  
**Tags:** @regression @checkout @payment @guest @requires-data

#### Scenario 5: OPC payment info step for Manual payment
**Given:** User on OPC selected Manual payment via `checkout/OpcSavePaymentMethod/`  
**When:** User enters valid card details and submits `checkout/OpcSavePaymentInfo/`  
**Then:** Confirm section loads with payment info summary  
**Test Data:** Valid test card data (4111111111111111)  
**Tags:** @regression @checkout @payment @customer @requires-data

#### Scenario 6: Check/Money Order requires no payment info step
**Given:** User selected Check/Money Order on OPC  
**When:** Payment method is saved via `checkout/OpcSavePaymentMethod/`  
**Then:** Confirm section loads directly without payment info form  
**Test Data:** Payment: Check/Money Order  
**Tags:** @regression @checkout @payment @guest @requires-data

---

### MODULE: Order Confirmation
**Base URL:** `/checkout/completed/{orderId}`  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: Order confirmation page displays order number
**Given:** User successfully placed an order via checkout  
**When:** User lands on `/checkout/completed/{orderId}`  
**Then:** Thank-you message, order number, and order total are displayed  
**Test Data:** Valid completed order ID  
**Tags:** @smoke @regression @order-confirmation @guest @requires-data

#### Scenario 2: Order confirmation email is queued
**Given:** "Order placed" message template is active; email account configured  
**When:** Order is successfully placed  
**Then:** Queued email record exists in admin for order placed notification  
**Test Data:** Customer email: e2e.guest@example.com  
**Tags:** @regression @order-confirmation @guest @requires-data

#### Scenario 3: Registered customer sees order in order history after checkout
**Given:** Registered customer completed checkout  
**When:** Customer navigates to `/order/history`  
**Then:** Newly placed order appears in list with correct total and status  
**Test Data:** Customer: john.doe@example.com  
**Tags:** @smoke @regression @order-confirmation @customer @requires-data

#### Scenario 4: Direct access to invalid order confirmation URL
**Given:** Order ID 999999 does not exist or belongs to another customer  
**When:** User navigates to `/checkout/completed/999999`  
**Then:** Error page or redirect occurs; order details are not exposed  
**Test Data:** Invalid orderId: 999999  
**Tags:** @regression @order-confirmation @guest

#### Scenario 5: Order confirmation shows correct line items
**Given:** Order was placed with 2 distinct products  
**When:** User views `/checkout/completed/{orderId}`  
**Then:** Both product names, quantities, and line prices match cart at time of purchase  
**Test Data:** Order with 2 line items  
**Tags:** @regression @order-confirmation @customer @requires-data

---

### MODULE: Customer Registration
**Base URL:** `/register/`  
**Priority:** High  
**User Role(s):** Guest

#### Scenario 1: Standard registration with valid data
**Given:** Registration type is Standard and registration is enabled  
**When:** Guest submits registration form with valid email, password, first/last name on `/register/`  
**Then:** Account is created and user sees `/registerresult` success or is logged in  
**Test Data:** Email: newuser.e2e@example.com; Password: Test@123456; First name: Alex; Last name: Johnson  
**Tags:** @smoke @regression @registration @guest

#### Scenario 2: Registration fails with duplicate email
**Given:** Customer with email john.doe@example.com already exists  
**When:** Guest attempts to register with the same email  
**Then:** Validation error indicates email is already registered  
**Test Data:** Duplicate email: john.doe@example.com  
**Tags:** @regression @registration @guest @requires-data

#### Scenario 3: Registration fails with password below minimum length
**Given:** `PasswordMinLength` is 6  
**When:** Guest submits registration with password "abc"  
**Then:** Password validation error is displayed and account is not created  
**Test Data:** Password: abc  
**Tags:** @regression @registration @guest

#### Scenario 4: Email validation registration requires activation link
**Given:** Registration type is EmailValidation  
**When:** Guest completes registration form  
**Then:** Success message instructs user to check email; account is inactive until `/customer/accountactivation/{token}` is visited  
**Test Data:** Email: validate.e2e@example.com  
**Tags:** @regression @registration @guest @requires-data

#### Scenario 5: Username availability check returns unavailable
**Given:** Usernames are enabled and username "johndoe" is taken  
**When:** Guest triggers `customer/checkusernameavailability?username=johndoe`  
**Then:** Response indicates username is not available  
**Test Data:** Username: johndoe  
**Tags:** @regression @registration @guest @requires-data

#### Scenario 6: Registration disabled redirects or shows message
**Given:** `UserRegistrationType` is Disabled  
**When:** Guest navigates to `/register/`  
**Then:** Registration form is unavailable and appropriate message is shown  
**Test Data:** CustomerSettings.UserRegistrationType = Disabled  
**Tags:** @regression @registration @guest @requires-data

---

### MODULE: Customer Login & Logout
**Base URL:** `/login/`, `/logout/`  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: Login with valid email and password
**Given:** Registered customer exists with known credentials  
**When:** User submits email and password on `/login/`  
**Then:** User is authenticated and redirected to homepage or return URL  
**Test Data:** Email: john.doe@example.com; Password: (test password)  
**Tags:** @smoke @regression @login @customer @requires-data

#### Scenario 2: Login fails with incorrect password
**Given:** Registered customer john.doe@example.com exists  
**When:** User submits correct email with wrong password  
**Then:** Error message is displayed and user remains unauthenticated  
**Test Data:** Email: john.doe@example.com; Password: WrongPass123  
**Tags:** @regression @login @guest @requires-data

#### Scenario 3: Logout ends customer session
**Given:** Customer is logged in  
**When:** User navigates to `/logout/`  
**Then:** Session is cleared and user is redirected as guest; My Account links are hidden  
**Test Data:** Logged-in customer session  
**Tags:** @smoke @regression @login @customer @requires-data

#### Scenario 4: Checkout as guest link from login page
**Given:** Anonymous checkout is enabled; cart has items  
**When:** Guest clicks "Checkout as Guest" on `/login/checkoutasguest`  
**Then:** User proceeds to checkout without authentication  
**Test Data:** Non-empty cart; AnonymousCheckoutAllowed = true  
**Tags:** @regression @login @guest @requires-data

#### Scenario 5: Account lockout after failed login attempts
**Given:** `FailedPasswordAllowedAttempts` is 3 and lockout is enabled  
**When:** User enters wrong password 3 consecutive times  
**Then:** Account is locked and further login attempts show lockout message  
**Test Data:** Email: lockout.test@example.com  
**Tags:** @regression @login @guest @requires-data

#### Scenario 6: Login redirects to admin when user has admin role
**Given:** User has Administrators customer role  
**When:** User logs in via `/login/`  
**Then:** User can access `/admin` and Administration link is visible on storefront  
**Test Data:** Admin email from install: admin@yourstore.com  
**Tags:** @regression @login @admin @requires-data

---

### MODULE: Password Recovery
**Base URL:** `/passwordrecovery`, `/passwordrecovery/confirm`  
**Priority:** High  
**User Role(s):** Guest | Customer

#### Scenario 1: Request password recovery email
**Given:** Customer with email john.doe@example.com exists  
**When:** User submits email on `/passwordrecovery` (`PasswordRecoverySend`)  
**Then:** Success message is shown and recovery email is queued  
**Test Data:** Email: john.doe@example.com  
**Tags:** @smoke @regression @password-recovery @guest @requires-data

#### Scenario 2: Reset password with valid recovery token
**Given:** User received password recovery email with valid token link  
**When:** User opens `/passwordrecovery/confirm?token={token}&email={email}` and submits new password  
**Then:** Password is updated and user can login with new password  
**Test Data:** New password: NewTest@123456; valid token from email  
**Tags:** @regression @password-recovery @guest @requires-data

#### Scenario 3: Password recovery for non-existent email
**Given:** Email is not registered in the system  
**When:** User submits unknown@notfound.com on password recovery form  
**Then:** Generic success or error message shown without revealing account existence (per security settings)  
**Test Data:** Email: unknown@notfound.com  
**Tags:** @regression @password-recovery @guest

#### Scenario 4: Expired recovery token rejected
**Given:** Password recovery token has expired  
**When:** User attempts to set new password via expired `/passwordrecovery/confirm` link  
**Then:** Error message indicates invalid or expired token  
**Test Data:** Expired token URL  
**Tags:** @regression @password-recovery @guest @requires-data

#### Scenario 5: New password must meet minimum length on recovery
**Given:** User on password recovery confirm page with valid token  
**When:** User submits new password shorter than `PasswordMinLength`  
**Then:** Validation error is shown and password is not changed  
**Test Data:** New password: "abc"  
**Tags:** @regression @password-recovery @guest @requires-data

---

### MODULE: My Account — Profile
**Base URL:** `/customer/info`, `/customer/changepassword`  
**Priority:** Medium  
**User Role(s):** Customer

#### Scenario 1: View customer info page
**Given:** Customer is logged in  
**When:** User navigates to `/customer/info`  
**Then:** Profile fields (email, name, newsletter checkbox) are displayed with current values  
**Test Data:** Customer: john.doe@example.com  
**Tags:** @regression @my-account @customer @requires-data

#### Scenario 2: Update profile first and last name
**Given:** Customer is on `/customer/info`  
**When:** User changes first name to "Jonathan" and last name to "Doe-Smith" and saves  
**Then:** Success notification appears and updated names persist on page reload  
**Test Data:** First name: Jonathan; Last name: Doe-Smith  
**Tags:** @regression @my-account @customer @requires-data

#### Scenario 3: Change password with valid current password
**Given:** Customer is logged in  
**When:** User navigates to `/customer/changepassword`, enters current and new password, and submits  
**Then:** Password is changed and user can re-login with new password  
**Test Data:** Current password: (known); New password: Changed@123456  
**Tags:** @regression @my-account @customer @requires-data

#### Scenario 4: Change password fails with wrong current password
**Given:** Customer on `/customer/changepassword`  
**When:** User enters incorrect current password and valid new password  
**Then:** Error message is displayed and password remains unchanged  
**Test Data:** Wrong current password: WrongOldPass  
**Tags:** @regression @my-account @customer @requires-data

---

### MODULE: My Account — Addresses
**Base URL:** `/customer/addresses`, `/customer/addressadd`, `/customer/addressedit/{addressId}`  
**Priority:** High  
**User Role(s):** Customer

#### Scenario 1: View saved addresses list
**Given:** Customer has at least one saved address  
**When:** User navigates to `/customer/addresses`  
**Then:** List of addresses with edit and delete actions is displayed  
**Test Data:** Customer: john.doe@example.com with saved address  
**Tags:** @smoke @regression @my-account @addresses @customer @requires-data

#### Scenario 2: Add new address
**Given:** Customer is logged in  
**When:** User completes `/customer/addressadd` form and saves  
**Then:** New address appears in `/customer/addresses` list  
**Test Data:** Address: 789 Pine Rd, Seattle, WA 98101, United States  
**Tags:** @regression @my-account @addresses @customer @requires-data

#### Scenario 3: Edit existing address
**Given:** Customer has saved address ID {addressId}  
**When:** User edits city on `/customer/addressedit/{addressId}` and saves  
**Then:** Updated city is reflected in address list  
**Test Data:** Updated city: Portland  
**Tags:** @regression @my-account @addresses @customer @requires-data

#### Scenario 4: Delete address via AJAX
**Given:** Customer has deletable saved address  
**When:** User clicks delete triggering `customer/addressdelete`  
**Then:** Address is removed from list without page error  
**Test Data:** Deletable address ID  
**Tags:** @regression @my-account @addresses @customer @requires-data

#### Scenario 5: Add address fails when required field missing
**Given:** Customer on address add form with `FirstNameRequired` enabled  
**When:** User submits form without first name  
**Then:** Validation error for first name is displayed  
**Test Data:** Empty first name field  
**Tags:** @regression @my-account @addresses @customer

#### Scenario 6: Unauthenticated user cannot access addresses
**Given:** User is not logged in  
**When:** Guest navigates to `/customer/addresses`  
**Then:** User is redirected to `/login/`  
**Test Data:** N/A  
**Tags:** @regression @my-account @addresses @guest

---

### MODULE: My Account — Order History
**Base URL:** `/order/history`, order details routes  
**Priority:** High  
**User Role(s):** Customer

#### Scenario 1: View order history list
**Given:** Customer has at least one completed order  
**When:** User navigates to `/order/history`  
**Then:** Paginated list of orders with order number, date, status, and total is displayed  
**Test Data:** Customer: john.doe@example.com with orders  
**Tags:** @smoke @regression @my-account @orders @customer @requires-data

#### Scenario 2: View order details
**Given:** Customer has order with ID {orderId}  
**When:** User clicks order link to view details (`Order/Details/{orderId}`)  
**Then:** Line items, billing/shipping addresses, totals, and payment/shipping status are shown  
**Test Data:** Valid customer order ID  
**Tags:** @regression @my-account @orders @customer @requires-data

#### Scenario 3: Download PDF invoice from order details
**Given:** Customer has completed order; PDF invoices enabled  
**When:** User clicks PDF invoice link (`Order/GetPdfInvoice/{orderId}`)  
**Then:** PDF file download starts with order number in filename  
**Test Data:** Completed order ID  
**Tags:** @regression @my-account @orders @customer @requires-data

#### Scenario 4: Cancel order when allowed
**Given:** Order status allows cancellation and `AllowCustomersCancelOrders` is true  
**When:** Customer clicks Cancel on order details (`Order/CancelOrder`)  
**Then:** Order status changes to Cancelled  
**Test Data:** Pending/cancellable order ID  
**Tags:** @regression @my-account @orders @customer @requires-data

#### Scenario 5: Re-order adds items back to cart
**Given:** Customer has previous order with available products; `IsReOrderAllowed` is true  
**When:** Customer clicks Re-order (`Order/ReOrder`)  
**Then:** All order items are added to `/cart/`  
**Test Data:** Previous order with in-stock products  
**Tags:** @regression @my-account @orders @customer @requires-data

#### Scenario 6: Customer cannot view another customer's order
**Given:** Order belongs to different customer account  
**When:** Logged-in customer navigates to another user's order details URL  
**Then:** Access is denied or page not found  
**Test Data:** Foreign order ID  
**Tags:** @regression @my-account @orders @customer @requires-data

---

### MODULE: My Account — Returns
**Base URL:** `/returnrequest/{orderId}`, `/returnrequest/history`  
**Priority:** Medium  
**User Role(s):** Customer

#### Scenario 1: Submit return request for order item
**Given:** Customer has deliverable order within return window; `ReturnRequestsEnabled` is true  
**When:** Customer navigates to `/returnrequest/{orderId}`, selects item, reason, quantity and submits (`ReturnRequestSubmit`)  
**Then:** Return request is created and confirmation message is shown  
**Test Data:** Order ID within 365 days; return reason: "Received wrong product"; qty: 1  
**Tags:** @regression @returns @customer @requires-data

#### Scenario 2: View return request history
**Given:** Customer has submitted at least one return request  
**When:** Customer navigates to `/returnrequest/history`  
**Then:** List of return requests with status and order reference is displayed  
**Test Data:** Customer with existing return request  
**Tags:** @regression @returns @customer @requires-data

#### Scenario 3: Return request blocked after return period expired
**Given:** Order was placed more than `NumberOfDaysReturnRequestAvailable` days ago  
**When:** Customer attempts to open `/returnrequest/{orderId}`  
**Then:** Return option is unavailable or error message is shown  
**Test Data:** Order older than 365 days  
**Tags:** @regression @returns @customer @requires-data

#### Scenario 4: Upload file attachment on return request
**Given:** Customer is on return request form with file upload enabled  
**When:** Customer uploads supporting document via `uploadfilereturnrequest`  
**Then:** File is attached and included with return submission  
**Test Data:** Test file: return-proof.pdf  
**Tags:** @regression @returns @customer @requires-data

---

### MODULE: My Account — Downloads
**Base URL:** `/customer/downloadableproducts`  
**Priority:** Medium  
**User Role(s):** Customer

#### Scenario 1: View list of purchased downloadable products
**Given:** Customer purchased a downloadable product with completed order  
**When:** Customer navigates to `/customer/downloadableproducts`  
**Then:** Downloadable product name and download button/link are listed  
**Test Data:** Downloadable product order for john.doe@example.com  
**Tags:** @regression @downloads @customer @requires-data

#### Scenario 2: Accept user agreement before download
**Given:** Downloadable product requires user agreement  
**When:** Customer clicks download and is shown `/customer/useragreement/{orderItemId}`  
**Then:** After accepting agreement, download proceeds via `Download/GetDownload`  
**Test Data:** Downloadable product with license agreement enabled  
**Tags:** @regression @downloads @customer @requires-data

#### Scenario 3: Download not available for unpaid order
**Given:** Customer has order with downloadable product but payment status is Pending  
**When:** Customer navigates to `/customer/downloadableproducts`  
**Then:** Download action is disabled or product is not listed  
**Test Data:** Unpaid order with downloadable item  
**Tags:** @regression @downloads @customer @requires-data

#### Scenario 4: Guest cannot access downloadable products page
**Given:** User is not authenticated  
**When:** Guest navigates to `/customer/downloadableproducts`  
**Then:** User is redirected to `/login/`  
**Test Data:** N/A  
**Tags:** @regression @downloads @guest

---

### MODULE: My Account — Reward Points
**Base URL:** `/rewardpoints/history`, checkout payment step  
**Priority:** Medium  
**User Role(s):** Customer

#### Scenario 1: View reward points balance and history
**Given:** Customer has reward points activity; reward points enabled  
**When:** Customer navigates to `/rewardpoints/history`  
**Then:** Current balance and transaction history (earned/redeemed) are displayed  
**Test Data:** Customer with reward points balance > 0  
**Tags:** @regression @reward-points @customer @requires-data

#### Scenario 2: Earn reward points on completed order
**Given:** Reward points accrual enabled; customer completes purchase  
**When:** Order reaches completed payment/shipping status  
**Then:** Reward points are added to customer balance per configured rate  
**Test Data:** Order total $100; points rate: 1 point per dollar  
**Tags:** @regression @reward-points @customer @requires-data

#### Scenario 3: Redeem reward points at checkout reduces total
**Given:** Customer has sufficient points; minimum redemption met  
**When:** Customer applies reward points on checkout payment step  
**Then:** Order total decreases and points are deducted from balance  
**Test Data:** 100 points balance; cart total $50  
**Tags:** @regression @reward-points @customer @requires-data

#### Scenario 4: Cannot redeem more points than balance
**Given:** Customer has 10 reward points  
**When:** Customer attempts checkout redemption requiring 500 points  
**Then:** Redemption is rejected or capped at available balance  
**Test Data:** Points balance: 10  
**Tags:** @regression @reward-points @customer @requires-data

---

### MODULE: Product Reviews & Ratings
**Base URL:** Product detail page, `/customer/productreviews`  
**Priority:** Medium  
**User Role(s):** Customer | Guest

#### Scenario 1: Registered customer submits product review
**Given:** Customer purchased product or reviews allowed without purchase; logged in  
**When:** Customer submits rating, title, and review text on product page (`ProductReviews` POST)  
**Then:** Review appears on product page (immediately or after approval per settings)  
**Test Data:** Product: "Build Your Own Computer"; Rating: 5; Title: "Great build"; Review: "Excellent customization options"  
**Tags:** @regression @reviews @customer @requires-data

#### Scenario 2: Guest cannot submit review when anonymous reviews disabled
**Given:** `AllowAnonymousUsersToReviewProduct` is false  
**When:** Guest attempts to submit review on product page  
**Then:** User is prompted to login or review form is hidden  
**Test Data:** Guest session  
**Tags:** @regression @reviews @guest @requires-data

#### Scenario 3: Vote review as helpful
**Given:** Approved product review exists on product page  
**When:** User clicks "Yes" on helpfulness (`Product/SetProductReviewHelpfulness`)  
**Then:** Helpful vote count increments  
**Test Data:** Existing review ID  
**Tags:** @regression @reviews @guest @requires-data

#### Scenario 4: View own reviews in My Account
**Given:** Customer submitted at least one review  
**When:** Customer navigates to `/customer/productreviews`  
**Then:** List of submitted reviews with product name and status is shown  
**Test Data:** Customer with submitted review  
**Tags:** @regression @reviews @customer @requires-data

---

### MODULE: Compare Products
**Base URL:** `/compareproducts/`  
**Priority:** Low  
**User Role(s):** Guest | Customer

#### Scenario 1: Add product to compare list
**Given:** Compare products enabled; user on product or catalog page  
**When:** User clicks "Add to compare list" (`Product/AddProductToCompareList`)  
**Then:** Product is added and compare link shows updated count  
**Test Data:** Product: "Build Your Own Computer"  
**Tags:** @regression @compare @guest @requires-data

#### Scenario 2: View compare products page
**Given:** User added 2 products to compare list  
**When:** User navigates to `/compareproducts/`  
**Then:** Side-by-side comparison table with attributes and prices is displayed  
**Test Data:** Two comparable products  
**Tags:** @regression @compare @guest @requires-data

#### Scenario 3: Clear compare list
**Given:** Compare list has products  
**When:** User clicks "Clear list" on compare page (`Product/ClearCompareList`)  
**Then:** Compare list is empty and compare page shows no items  
**Test Data:** N/A  
**Tags:** @regression @compare @guest @requires-data

---

### MODULE: Recently Viewed Products
**Base URL:** `/recentlyviewedproducts/`  
**Priority:** Low  
**User Role(s):** Guest | Customer

#### Scenario 1: Product appears in recently viewed after browsing
**Given:** `RecentlyViewedProductsEnabled` is true  
**When:** User views product detail page then navigates to `/recentlyviewedproducts/`  
**Then:** Recently viewed product appears in the list  
**Test Data:** Product: "Digital Storm VANQUISH 3 Custom PC"  
**Tags:** @regression @recently-viewed @guest @requires-data

#### Scenario 2: Recently viewed respects maximum count setting
**Given:** `RecentlyViewedProductsNumber` is 3  
**When:** User views 5 different products sequentially  
**Then:** Recently viewed page shows only the last 3 products  
**Test Data:** 5 distinct product URLs  
**Tags:** @regression @recently-viewed @guest @requires-data

#### Scenario 3: Recently viewed page empty for new session
**Given:** New guest session with no product views  
**When:** User navigates to `/recentlyviewedproducts/`  
**Then:** Empty list or "no recently viewed" message is shown  
**Test Data:** Fresh browser session  
**Tags:** @regression @recently-viewed @guest

---

### MODULE: Newsletter Subscription
**Base URL:** `subscribenewsletter` (AJAX), `/newsletter/subscriptionactivation/{token}/{active}`  
**Priority:** Medium  
**User Role(s):** Guest | Customer

#### Scenario 1: Subscribe to newsletter via footer
**Given:** Newsletter is enabled; guest on any page with newsletter block  
**When:** Guest enters email newsletter@test.example.com and clicks Subscribe (`Newsletter/SubscribeNewsletter`)  
**Then:** Success message confirms subscription or activation email sent  
**Test Data:** Email: newsletter@test.example.com  
**Tags:** @regression @newsletter @guest

#### Scenario 2: Unsubscribe from newsletter via footer
**Given:** Email is already subscribed  
**When:** User enters subscribed email and clicks Unsubscribe  
**Then:** Subscription status changes to unsubscribed  
**Test Data:** Subscribed email: newsletter@test.example.com  
**Tags:** @regression @newsletter @guest @requires-data

#### Scenario 3: Activate subscription via email link
**Given:** Double opt-in enabled; subscription pending activation  
**When:** User clicks activation link `/newsletter/subscriptionactivation/{token}/true`  
**Then:** Subscription is confirmed active  
**Test Data:** Valid activation token from email  
**Tags:** @regression @newsletter @guest @requires-data

#### Scenario 4: Subscribe with invalid email format
**Given:** Newsletter block visible  
**When:** User enters "not-an-email" and submits  
**Then:** Validation error is returned via AJAX  
**Test Data:** Invalid email: not-an-email  
**Tags:** @regression @newsletter @guest

---

### MODULE: Contact Us
**Base URL:** `/contactus`, vendor contact routes  
**Priority:** Medium  
**User Role(s):** Guest | Customer

#### Scenario 1: Submit store contact us form
**Given:** Contact us page is accessible  
**When:** User fills Full name, Email, Enquiry and submits (`Common/ContactUsSend`)  
**Then:** Success message is displayed and enquiry email is queued to store owner  
**Test Data:** Name: Test User; Email: contact.e2e@example.com; Enquiry: "Question about shipping times"  
**Tags:** @regression @contact @guest

#### Scenario 2: Contact us fails with empty enquiry
**Given:** User on `/contactus`  
**When:** User submits form with empty enquiry field  
**Then:** Validation error requires enquiry text  
**Test Data:** Empty enquiry  
**Tags:** @regression @contact @guest

#### Scenario 3: Submit contact vendor form
**Given:** Vendor page exists with contact enabled  
**When:** User submits vendor contact form via `Common/ContactVendorSend`  
**Then:** Success message shown and vendor notification is queued  
**Test Data:** Vendor ID; enquiry: "Wholesale pricing question"  
**Tags:** @regression @contact @guest @requires-data

#### Scenario 4: CAPTCHA blocks contact form when enabled
**Given:** CAPTCHA enabled on contact us page  
**When:** User submits form without completing CAPTCHA  
**Then:** Submission is rejected with CAPTCHA error  
**Test Data:** CAPTCHA enabled in SecuritySettings  
**Tags:** @regression @contact @guest @requires-data

---

### MODULE: Back-in-Stock Subscription
**Base URL:** `BackInStockSubscription/SubscribePopup`, `/backinstocksubscription/manage`  
**Priority:** Low  
**User Role(s):** Customer

#### Scenario 1: Subscribe to back-in-stock notification
**Given:** Product is out of stock and back-in-stock subscriptions enabled; customer logged in  
**When:** Customer opens subscribe popup and submits email (`SubscribePopupPOST`)  
**Then:** Subscription is created and confirmation message shown  
**Test Data:** OOS product SKU: OOS-TEST-001; Customer email  
**Tags:** @regression @back-in-stock @customer @requires-data

#### Scenario 2: Manage back-in-stock subscriptions in My Account
**Given:** Customer has active back-in-stock subscription  
**When:** Customer navigates to back-in-stock subscriptions page and deletes selected entry  
**Then:** Subscription is removed from list  
**Test Data:** Existing subscription record  
**Tags:** @regression @back-in-stock @customer @requires-data

#### Scenario 3: Guest prompted to login for back-in-stock subscribe
**Given:** Product out of stock; guest not logged in  
**When:** Guest attempts back-in-stock subscribe  
**Then:** Login prompt or redirect to `/login/` is shown  
**Test Data:** Guest session; OOS product  
**Tags:** @regression @back-in-stock @guest @requires-data

---

### MODULE: Gift Cards (purchase + redeem)
**Base URL:** `/cart/`, `/customer/checkgiftcardbalance`  
**Priority:** Medium  
**User Role(s):** Guest | Customer

#### Scenario 1: Purchase gift card product with recipient details
**Given:** Gift card product exists with recipient fields  
**When:** Customer adds gift card to cart with recipient name/email/message and completes checkout  
**Then:** Gift card coupon code is generated after order completion  
**Test Data:** Gift card product; Recipient: gift.recipient@example.com; Sender message: "Happy Birthday"  
**Tags:** @regression @gift-card @customer @requires-data

#### Scenario 2: Redeem gift card coupon at cart
**Given:** Active gift card with remaining balance exists  
**When:** User enters gift card coupon code on `/cart/` and clicks Apply gift card (`ApplyGiftCard`)  
**Then:** Gift card discount appears in order totals  
**Test Data:** Gift card code: GC-TEST-12345; balance: $50  
**Tags:** @smoke @regression @gift-card @guest @requires-data

#### Scenario 3: Check gift card balance in My Account
**Given:** Customer logged in; valid gift card code exists  
**When:** Customer enters coupon code on `/customer/checkgiftcardbalance` and submits (`CheckBalance`)  
**Then:** Remaining balance is displayed  
**Test Data:** Gift card code: GC-TEST-12345  
**Tags:** @regression @gift-card @customer @requires-data

#### Scenario 4: Invalid gift card code rejected at cart
**Given:** User has items in cart  
**When:** User applies invalid gift card code "GC-INVALID-999"  
**Then:** Error message shown; no discount applied  
**Test Data:** Invalid code: GC-INVALID-999  
**Tags:** @regression @gift-card @guest

#### Scenario 5: Remove applied gift card from cart
**Given:** Valid gift card applied to cart  
**When:** User clicks remove gift card (`RemoveGiftCardCode`)  
**Then:** Gift card discount is removed and total recalculated  
**Test Data:** Applied gift card code  
**Tags:** @regression @gift-card @guest @requires-data

---

### MODULE: Vendor Application & Profile
**Base URL:** `/vendor/apply`, `/vendor/info`  
**Priority:** Medium  
**User Role(s):** Customer | Vendor

#### Scenario 1: Apply for vendor account
**Given:** Vendors enabled; registered customer logged in  
**When:** Customer completes `/vendor/apply` form and submits (`ApplyVendorSubmit`)  
**Then:** Application is submitted and pending approval message is shown  
**Test Data:** Name: E2E Vendor Shop; Email: vendor.apply@example.com; Description: "Electronics reseller"  
**Tags:** @regression @vendor @customer @requires-data

#### Scenario 2: Approved vendor edits profile
**Given:** Customer has approved vendor account with Vendors role  
**When:** Vendor navigates to `/vendor/info` and updates description and saves  
**Then:** Updated vendor profile is visible on public vendor page  
**Test Data:** Vendor account; updated description text  
**Tags:** @regression @vendor @customer @requires-data

#### Scenario 3: Vendor application rejected when vendors disabled
**Given:** `VendorSettings.VendorsEnabled` is false  
**When:** Customer navigates to `/vendor/apply`  
**Then:** Application form is unavailable  
**Test Data:** VendorsEnabled = false  
**Tags:** @regression @vendor @customer @requires-data

#### Scenario 4: Vendor removes profile picture
**Given:** Approved vendor with uploaded profile picture  
**When:** Vendor clicks remove picture on `/vendor/info` (`Vendor/RemovePicture`)  
**Then:** Picture is removed and default placeholder is shown  
**Test Data:** Vendor with existing picture  
**Tags:** @regression @vendor @customer @requires-data

---

### MODULE: Blog
**Base URL:** `/blog`, blog post SEO URLs  
**Priority:** Low  
**User Role(s):** Guest | Customer

#### Scenario 1: View blog post list
**Given:** At least one published blog post exists  
**When:** User navigates to `/blog`  
**Then:** Blog posts are listed with title, date, and read-more links  
**Test Data:** Published blog post  
**Tags:** @regression @blog @guest @requires-data

#### Scenario 2: View single blog post with comments
**Given:** Blog post exists with comments enabled  
**When:** User navigates to blog post SEO URL  
**Then:** Full post body and comment section are displayed  
**Test Data:** Blog post URL slug  
**Tags:** @regression @blog @guest @requires-data

#### Scenario 3: Submit blog comment
**Given:** User on blog post page; comments allowed  
**When:** User submits comment text via `Blog/BlogCommentAdd`  
**Then:** Comment appears (immediately or after approval per settings)  
**Test Data:** Comment: "Informative post, thank you!"  
**Tags:** @regression @blog @customer @requires-data

---

### MODULE: CMS Topics / Static Pages
**Base URL:** Topic SEO URLs (e.g. `/about-us`, `/terms-of-service`)  
**Priority:** Medium  
**User Role(s):** Guest | Customer

#### Scenario 1: View public topic page
**Given:** Published topic "About Us" exists with SEO name `about-us`  
**When:** User navigates to `/about-us`  
**Then:** Topic title and HTML body content are displayed  
**Test Data:** Topic system name: AboutUs; slug: about-us  
**Tags:** @regression @topics @guest @requires-data

#### Scenario 2: Unlock password-protected topic
**Given:** Topic is password protected  
**When:** User enters correct password via `Topic/Authenticate` AJAX  
**Then:** Topic content is revealed on page  
**Test Data:** Topic password: TestTopicPass123  
**Tags:** @regression @topics @guest @requires-data

#### Scenario 3: Wrong password on protected topic rejected
**Given:** Topic is password protected  
**When:** User submits incorrect password  
**Then:** Error message shown and content remains hidden  
**Test Data:** Wrong password: wrongpass  
**Tags:** @regression @topics @guest @requires-data

#### Scenario 4: View topic in popup mode
**Given:** Topic configured for popup display  
**When:** User triggers topic popup link (`Topic/TopicDetailsPopup`)  
**Then:** Topic content opens in modal/popup partial view  
**Test Data:** Popup-enabled topic  
**Tags:** @regression @topics @guest @requires-data

---

### MODULE: Admin Login & Security
**Base URL:** `/admin/login`, `/admin`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Admin login with valid credentials
**Given:** Admin user exists with Administrators role  
**When:** User submits valid email/password on `/admin/login`  
**Then:** User is redirected to `/admin` dashboard  
**Test Data:** Email: admin@yourstore.com; Password: (install password)  
**Tags:** @smoke @regression @admin-login @admin @requires-data

#### Scenario 2: Admin login fails with invalid password
**Given:** Admin account exists  
**When:** User submits correct email with wrong password  
**Then:** Error message displayed; access to `/admin` is denied  
**Test Data:** Wrong password: InvalidAdminPass  
**Tags:** @regression @admin-login @admin @requires-data

#### Scenario 3: Non-admin customer denied admin area access
**Given:** Customer with Registered role only (no admin permissions)  
**When:** Customer navigates to `/admin`  
**Then:** Access denied or redirect to login/access denied page  
**Test Data:** Customer: john.doe@example.com  
**Tags:** @regression @admin-login @customer @requires-data

#### Scenario 4: Admin logout ends admin session
**Given:** Admin is logged into admin panel  
**When:** Admin logs out from admin area  
**Then:** Admin session ends and `/admin` requires re-authentication  
**Test Data:** Active admin session  
**Tags:** @regression @admin-login @admin @requires-data

#### Scenario 5: MFA verification required when enabled
**Given:** Google Authenticator MFA enabled for admin; admin credentials valid  
**When:** Admin logs in and is redirected to `/multi-factor-verification/`  
**Then:** Valid TOTP code completes login; invalid code is rejected  
**Test Data:** Valid TOTP from Google Authenticator app  
**Tags:** @regression @admin-login @admin @requires-data

#### Scenario 6: CAPTCHA on admin login when configured
**Given:** CAPTCHA enabled for admin login  
**When:** Admin submits login without CAPTCHA completion  
**Then:** Login is rejected with CAPTCHA validation error  
**Test Data:** CAPTCHA enabled  
**Tags:** @regression @admin-login @admin @requires-data

---

### MODULE: Admin Dashboard
**Base URL:** `/admin`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Dashboard loads with statistics widgets
**Given:** Admin is authenticated  
**When:** Admin navigates to `/admin` (Home/Index)  
**Then:** Dashboard renders with order statistics and report widgets  
**Test Data:** Admin session  
**Tags:** @smoke @regression @admin-dashboard @admin @requires-data

#### Scenario 2: Load order statistics chart by period
**Given:** Admin on dashboard  
**When:** Admin selects period and triggers `Order/LoadOrderStatistics`  
**Then:** Chart data updates for selected period (week/month/year)  
**Test Data:** Period: month  
**Tags:** @regression @admin-dashboard @admin @requires-data

#### Scenario 3: Bestsellers brief report displays on dashboard
**Given:** Store has completed orders with products  
**When:** Dashboard loads bestseller widgets (`BestsellersBriefReportByQuantityList`)  
**Then:** Top selling products by quantity are listed  
**Test Data:** Store with order history  
**Tags:** @regression @admin-dashboard @admin @requires-data

#### Scenario 4: Incomplete orders report widget shows pending orders
**Given:** Orders exist in pending/incomplete status  
**When:** Dashboard loads incomplete orders report  
**Then:** Count of incomplete orders is displayed  
**Test Data:** Pending orders in system  
**Tags:** @regression @admin-dashboard @admin @requires-data

---

### MODULE: Product Management (CRUD + attributes + images)
**Base URL:** `/admin/product/list`, `/admin/product/create`, `/admin/product/edit/{id}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Create new simple product
**Given:** Admin on product list with create permission  
**When:** Admin fills product name, SKU, price, publishes and saves on `/admin/product/create`  
**Then:** Product appears in `/admin/product/list` and on storefront when published  
**Test Data:** Name: E2E Test Laptop; SKU: E2E-LAP-001; Price: 999.99; Published: true  
**Tags:** @smoke @regression @admin-products @admin @requires-data

#### Scenario 2: Edit existing product price
**Given:** Product E2E-LAP-001 exists  
**When:** Admin updates price to 899.99 on `/admin/product/edit/{id}` and saves  
**Then:** New price reflected in admin and storefront product page  
**Test Data:** Product ID; new price: 899.99  
**Tags:** @regression @admin-products @admin @requires-data

#### Scenario 3: Delete product
**Given:** Unreferenced test product exists  
**When:** Admin deletes product from edit page (`Product/Delete`)  
**Then:** Product removed from list and no longer visible on storefront  
**Test Data:** Deletable product ID  
**Tags:** @regression @admin-products @admin @requires-data

#### Scenario 4: Add product attribute mapping and combination
**Given:** Product attribute "Color" exists; admin editing product  
**When:** Admin adds attribute mapping and creates combination with unique SKU  
**Then:** Combination appears in combinations tab with distinct SKU and price  
**Test Data:** Attribute: Color; Values: Red/Blue; Combination SKU: E2E-LAP-001-RED  
**Tags:** @regression @admin-products @admin @requires-data

#### Scenario 5: Upload product picture
**Given:** Admin editing product on Pictures tab  
**When:** Admin uploads JPEG image file  
**Then:** Picture appears in product gallery and on storefront detail page  
**Test Data:** Image file: product-test.jpg  
**Tags:** @regression @admin-products @admin @requires-data

#### Scenario 6: Bulk delete selected products
**Given:** Multiple test products selected in product list  
**When:** Admin clicks Delete selected (`DeleteSelected`)  
**Then:** All selected products are removed from catalog  
**Test Data:** 2+ deletable product IDs  
**Tags:** @regression @admin-products @admin @requires-data

---

### MODULE: Category Management
**Base URL:** `/admin/category/list`, `/admin/category/create`, `/admin/category/edit/{id}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Create root category
**Given:** Admin has category create permission  
**When:** Admin creates category "E2E Test Category" on `/admin/category/create` and saves  
**Then:** Category appears in category tree on list page  
**Test Data:** Name: E2E Test Category; Published: true  
**Tags:** @smoke @regression @admin-categories @admin @requires-data

#### Scenario 2: Create subcategory under parent
**Given:** Parent category "Computers" exists  
**When:** Admin creates subcategory with parent set to Computers  
**Then:** Subcategory appears nested under parent in tree  
**Test Data:** Subcategory: E2E Sub Laptops; Parent: Computers  
**Tags:** @regression @admin-categories @admin @requires-data

#### Scenario 3: Assign product to category
**Given:** Category and product exist  
**When:** Admin adds product mapping on category edit page Products tab  
**Then:** Product appears in category on storefront  
**Test Data:** Category ID; Product: E2E-LAP-001  
**Tags:** @regression @admin-categories @admin @requires-data

#### Scenario 4: Edit category SEO name
**Given:** Category exists  
**When:** Admin updates SEO search engine friendly name to `e2e-test-category`  
**Then:** Category accessible at `/e2e-test-category` on storefront  
**Test Data:** SEO slug: e2e-test-category  
**Tags:** @regression @admin-categories @admin @requires-data

#### Scenario 5: Delete category without products
**Given:** Empty test category exists  
**When:** Admin deletes category  
**Then:** Category removed from list and returns 404 on storefront  
**Test Data:** Empty category ID  
**Tags:** @regression @admin-categories @admin @requires-data

#### Scenario 6: Unpublish category hides from storefront
**Given:** Published category with products  
**When:** Admin sets Published = false and saves  
**Then:** Category is not visible in storefront navigation (unless direct URL allowed)  
**Test Data:** Category ID  
**Tags:** @regression @admin-categories @admin @requires-data

---

### MODULE: Manufacturer Management
**Base URL:** `/admin/manufacturer/list`, `/admin/manufacturer/create`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Create manufacturer
**Given:** Admin has manufacturer create permission  
**When:** Admin creates manufacturer "E2E Brand Co" on `/admin/manufacturer/create`  
**Then:** Manufacturer appears in list and on `/manufacturer/all/` storefront  
**Test Data:** Name: E2E Brand Co; Published: true  
**Tags:** @regression @admin-manufacturers @admin @requires-data

#### Scenario 2: Assign product to manufacturer
**Given:** Manufacturer and product exist  
**When:** Admin maps product on manufacturer edit Products tab  
**Then:** Product appears on manufacturer page on storefront  
**Test Data:** Manufacturer ID; Product ID  
**Tags:** @regression @admin-manufacturers @admin @requires-data

#### Scenario 3: Edit manufacturer SEO slug
**Given:** Manufacturer exists  
**When:** Admin sets SEO name to `e2e-brand-co`  
**Then:** Manufacturer page accessible at `/e2e-brand-co`  
**Test Data:** SEO slug: e2e-brand-co  
**Tags:** @regression @admin-manufacturers @admin @requires-data

#### Scenario 4: Delete manufacturer
**Given:** Test manufacturer with no critical dependencies  
**When:** Admin deletes manufacturer  
**Then:** Manufacturer removed from admin list and storefront  
**Test Data:** Deletable manufacturer ID  
**Tags:** @regression @admin-manufacturers @admin @requires-data

---

### MODULE: Order Management (view + status change + refund)
**Base URL:** `/admin/order/list`, `/admin/order/edit/{id}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: View order list with filters
**Given:** Orders exist in system  
**When:** Admin navigates to `/admin/order/list` and applies status filter "Pending"  
**Then:** Filtered order grid displays matching orders  
**Test Data:** Order status filter: Pending  
**Tags:** @smoke @regression @admin-orders @admin @requires-data

#### Scenario 2: View order detail
**Given:** Order ID {orderId} exists  
**When:** Admin opens `/admin/order/edit/{orderId}`  
**Then:** Order line items, addresses, totals, payment and shipping status are displayed  
**Test Data:** Valid order ID  
**Tags:** @regression @admin-orders @admin @requires-data

#### Scenario 3: Change order status
**Given:** Order in Pending status  
**When:** Admin changes order status to Processing via `Order/ChangeOrderStatus`  
**Then:** Order status updates and status history reflects change  
**Test Data:** Order ID; new status: Processing  
**Tags:** @regression @admin-orders @admin @requires-data

#### Scenario 4: Mark order as paid
**Given:** Order with Pending payment status  
**When:** Admin clicks Mark as paid (`Order/MarkOrderAsPaid`)  
**Then:** Payment status changes to Paid  
**Test Data:** Unpaid order ID  
**Tags:** @smoke @regression @admin-orders @admin @requires-data

#### Scenario 5: Refund order offline
**Given:** Paid order eligible for refund  
**When:** Admin clicks Refund offline (`Order/RefundOrderOffline`)  
**Then:** Payment status changes to Refunded  
**Test Data:** Paid order ID  
**Tags:** @regression @admin-orders @admin @requires-data

#### Scenario 6: Cancel order from admin
**Given:** Order in cancellable status  
**When:** Admin clicks Cancel order (`Order/CancelOrder`)  
**Then:** Order status becomes Cancelled  
**Test Data:** Cancellable order ID  
**Tags:** @regression @admin-orders @admin @requires-data

---

### MODULE: Shipment Management
**Base URL:** `/admin/order/shipmentlist`, `/admin/order/addshipment/{orderId}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: View shipment list
**Given:** Shipments exist for orders  
**When:** Admin navigates to `/admin/order/shipmentlist`  
**Then:** Shipment grid shows order ID, tracking number, shipped date, status  
**Test Data:** Existing shipments  
**Tags:** @regression @admin-shipments @admin @requires-data

#### Scenario 2: Create shipment for order
**Given:** Order in Processing status with shippable items not fully shipped  
**When:** Admin creates shipment on `/admin/order/addshipment/{orderId}` selecting items and qty  
**Then:** Shipment record created and linked to order  
**Test Data:** Order ID; item qty to ship: 1  
**Tags:** @smoke @regression @admin-shipments @admin @requires-data

#### Scenario 3: Set shipment tracking number
**Given:** Shipment exists  
**When:** Admin enters tracking number via `Order/SetTrackingNumber`  
**Then:** Tracking number saved and visible on customer shipment details  
**Test Data:** Tracking: 1Z999AA10123456784  
**Tags:** @regression @admin-shipments @admin @requires-data

#### Scenario 4: Mark shipment as shipped
**Given:** Shipment in pending state  
**When:** Admin clicks Set as shipped (`Order/SetAsShipped`)  
**Then:** Shipment status updates to Shipped and customer notified per template  
**Test Data:** Shipment ID  
**Tags:** @regression @admin-shipments @admin @requires-data

#### Scenario 5: Mark shipment as delivered
**Given:** Shipment in Shipped status  
**When:** Admin clicks Set as delivered (`Order/SetAsDelivered`)  
**Then:** Delivery date recorded and order may auto-complete per settings  
**Test Data:** Shipped shipment ID  
**Tags:** @regression @admin-shipments @admin @requires-data

#### Scenario 6: Download packaging slip PDF
**Given:** Shipment exists  
**When:** Admin clicks PDF packaging slip (`Order/PdfPackagingSlip`)  
**Then:** PDF download starts with shipment contents  
**Test Data:** Shipment ID  
**Tags:** @regression @admin-shipments @admin @requires-data

---

### MODULE: Customer Management (CRUD + roles + impersonation)
**Base URL:** `/admin/customer/list`, `/admin/customer/edit/{id}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: View customer list with search
**Given:** Customers exist in system  
**When:** Admin searches by email "john.doe@example.com" on `/admin/customer/list`  
**Then:** Matching customer record appears in grid  
**Test Data:** Email search: john.doe@example.com  
**Tags:** @regression @admin-customers @admin @requires-data

#### Scenario 2: Create new customer from admin
**Given:** Admin has customer create permission  
**When:** Admin creates customer with email, password, roles on `/admin/customer/create`  
**Then:** Customer appears in list and can login on storefront  
**Test Data:** Email: admin.created@example.com; Password: AdminCreate@123  
**Tags:** @regression @admin-customers @admin @requires-data

#### Scenario 3: Assign customer role to customer
**Given:** Customer role "Forum Moderators" (custom) exists  
**When:** Admin assigns role on customer edit Customer roles tab  
**Then:** Customer inherits role permissions/attributes  
**Test Data:** Customer ID; role: custom role  
**Tags:** @regression @admin-customers @admin @requires-data

#### Scenario 4: Impersonate customer
**Given:** Admin has impersonation permission  
**When:** Admin clicks Impersonate on customer edit page  
**Then:** Admin session acts as customer on storefront with impersonation banner  
**Test Data:** Customer: john.doe@example.com  
**Tags:** @smoke @regression @admin-customers @admin @requires-data

#### Scenario 5: Export customers to Excel
**Given:** Customers exist; admin has export permission  
**When:** Admin clicks Export Excel all on customer list  
**Then:** Excel file downloads containing customer records  
**Test Data:** N/A  
**Tags:** @regression @admin-customers @admin @requires-data

#### Scenario 6: Delete customer
**Given:** Deletable test customer with no critical orders  
**When:** Admin deletes customer from edit page  
**Then:** Customer removed from list and cannot login  
**Test Data:** Test customer ID  
**Tags:** @regression @admin-customers @admin @requires-data

---

### MODULE: Discount & Coupon Management
**Base URL:** `/admin/discount/list`, `/admin/discount/create`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Create percentage discount with coupon code
**Given:** Admin has discount create permission  
**When:** Admin creates 10% discount with coupon "SAVE10" on `/admin/discount/create`  
**Then:** Discount appears in list as active  
**Test Data:** Name: E2E 10 Percent Off; Coupon: SAVE10; Discount: 10%  
**Tags:** @smoke @regression @admin-discounts @admin @requires-data

#### Scenario 2: Apply coupon on storefront cart
**Given:** Active discount SAVE10 exists; cart meets requirements  
**When:** Customer applies SAVE10 on `/cart/`  
**Then:** 10% discount applied to order total  
**Test Data:** Coupon: SAVE10  
**Tags:** @smoke @regression @admin-discounts @customer @requires-data

#### Scenario 3: Discount with start/end date not active outside range
**Given:** Discount configured with future start date  
**When:** Customer applies coupon before start date  
**Then:** Coupon rejected as invalid or not yet active  
**Test Data:** Future-dated discount coupon  
**Tags:** @regression @admin-discounts @guest @requires-data

#### Scenario 4: Add customer role requirement to discount
**Given:** Discount requirement plugin "Must be assigned to customer role" enabled  
**When:** Admin adds requirement Registered role only  
**Then:** Guest applying coupon receives error; registered customer succeeds  
**Test Data:** Role-restricted coupon: REGONLY15  
**Tags:** @regression @admin-discounts @admin @requires-data

#### Scenario 5: Delete discount
**Given:** Test discount exists  
**When:** Admin deletes discount from edit page  
**Then:** Coupon no longer works on storefront cart  
**Test Data:** Deletable discount ID  
**Tags:** @regression @admin-discounts @admin @requires-data

#### Scenario 6: Fixed amount discount applied correctly
**Given:** $20 fixed discount with coupon "FLAT20" exists  
**When:** Customer with cart subtotal $100 applies FLAT20  
**Then:** Order total reduced by exactly $20  
**Test Data:** Coupon: FLAT20; cart: $100  
**Tags:** @regression @admin-discounts @customer @requires-data

---

### MODULE: Tax Configuration
**Base URL:** `/admin/tax/providers`, `/admin/setting/tax`, `/admin/tax/categories`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Configure manual tax provider rates
**Given:** Tax.FixedOrByCountryStateZip plugin active  
**When:** Admin adds tax rate for US/NY at 8% on tax provider configuration  
**Then:** Tax calculated at checkout for NY addresses  
**Test Data:** Country: US; State: NY; Rate: 8%  
**Tags:** @smoke @regression @admin-tax @admin @requires-data

#### Scenario 2: Verify tax applied at checkout
**Given:** Tax rate configured for customer billing state  
**When:** Customer completes checkout with taxable product  
**Then:** Order total includes tax line matching configured rate  
**Test Data:** Product $100; tax rate 8%; expected tax $8  
**Tags:** @regression @admin-tax @customer @requires-data

#### Scenario 3: Tax-exempt customer role skips tax
**Given:** Customer role has TaxExempt = true  
**When:** Customer in that role completes checkout  
**Then:** Order tax total is $0  
**Test Data:** Tax-exempt role customer  
**Tags:** @regression @admin-tax @customer @requires-data

#### Scenario 4: Create tax category and assign to product
**Given:** Admin on `/admin/tax/categories`  
**When:** Admin creates tax category "Electronics" and assigns to product  
**Then:** Product uses category-specific tax rules at checkout  
**Test Data:** Tax category: Electronics  
**Tags:** @regression @admin-tax @admin @requires-data

#### Scenario 5: Switch tax display type on storefront
**Given:** Catalog prices exclude tax  
**When:** Customer switches tax display to incl tax via `/changetaxtype/{id}`  
**Then:** Displayed prices update to include tax  
**Test Data:** Tax display type ID  
**Tags:** @regression @admin-tax @guest @requires-data

---

### MODULE: Shipping Configuration
**Base URL:** `/admin/shipping/providers`, `/admin/shipping/methods`, `/admin/shipping/warehouses`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Configure fixed shipping rate
**Given:** Shipping.FixedByWeightByTotal plugin active  
**When:** Admin configures fixed rate $5.00 for Ground shipping method  
**Then:** Checkout displays $5.00 shipping for qualifying cart  
**Test Data:** Fixed rate: $5.00; method: Ground  
**Tags:** @smoke @regression @admin-shipping @admin @requires-data

#### Scenario 2: Restrict shipping method by country
**Given:** Shipping method exists  
**When:** Admin restricts method to United States only on `/admin/shipping/methods`  
**Then:** Customer with non-US address does not see method at checkout  
**Test Data:** Restriction: US only; test country: Germany  
**Tags:** @regression @admin-shipping @admin @requires-data

#### Scenario 3: Create warehouse
**Given:** Admin has shipping configuration permission  
**When:** Admin creates warehouse "E2E East Coast WH" with address  
**Then:** Warehouse available for product inventory assignment  
**Test Data:** Warehouse name: E2E East Coast WH; Address: NY  
**Tags:** @regression @admin-shipping @admin @requires-data

#### Scenario 4: Shipping estimate on cart reflects configured rates
**Given:** Fixed shipping configured  
**When:** Customer runs shipping estimate on `/cart/` via `cart/estimateshipping`  
**Then:** Returned options include configured rate  
**Test Data:** US address ZIP 10001  
**Tags:** @regression @admin-shipping @guest @requires-data

#### Scenario 5: Enable pickup in store shipping option
**Given:** Pickup.PickupInStore plugin active with pickup point configured  
**When:** Customer selects pickup point at checkout shipping step  
**Then:** Shipping fee reflects pickup rate (often $0)  
**Test Data:** Pickup point: Main Store  
**Tags:** @regression @admin-shipping @customer @requires-data

---

### MODULE: Payment Method Configuration
**Base URL:** `/admin/payment/methods`, `/admin/payment/configure/{systemName}`  
**Priority:** High  
**User Role(s):** Admin

#### Scenario 1: Activate Check/Money Order payment method
**Given:** Check/Money Order plugin installed  
**When:** Admin activates method on `/admin/payment/methods`  
**Then:** Method appears at storefront checkout payment step  
**Test Data:** Payments.CheckMoneyOrder  
**Tags:** @smoke @regression @admin-payment @admin @requires-data

#### Scenario 2: Restrict payment method by country
**Given:** Manual payment active  
**When:** Admin restricts Manual payment to United States on payment restrictions page  
**Then:** Non-US customers do not see Manual payment at checkout  
**Test Data:** Restriction country: US  
**Tags:** @regression @admin-payment @admin @requires-data

#### Scenario 3: Configure Manual payment additional fee
**Given:** Manual payment plugin configuration page  
**When:** Admin sets additional fee $2.00 per order  
**Then:** Checkout order total includes $2.00 payment method fee  
**Test Data:** Additional fee: $2.00  
**Tags:** @regression @admin-payment @admin @requires-data

#### Scenario 4: Deactivate payment method hides from checkout
**Given:** Check/Money Order active  
**When:** Admin deactivates Check/Money Order  
**Then:** Method no longer listed on storefront checkout  
**Test Data:** Deactivated plugin  
**Tags:** @regression @admin-payment @admin @requires-data

#### Scenario 5: Configure PayPal Commerce credentials
**Given:** PayPal Commerce plugin installed  
**When:** Admin enters Client ID and Secret on `/admin/PayPalCommerce/Configure`  
**Then:** PayPal appears as checkout option when credentials valid  
**Test Data:** PayPal sandbox Client ID/Secret  
**Tags:** @regression @admin-payment @admin @requires-data

---

### MODULE: Store Configuration & Multi-store
**Base URL:** `/admin/store/list`, `/admin/store/create`, `/admin/setting/generalcommon`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Create second store
**Given:** Admin has store management permission  
**When:** Admin creates store "E2E Store 2" with URL and hosts on `/admin/store/create`  
**Then:** Second store appears in store list and header store selector  
**Test Data:** Name: E2E Store 2; URL: http://store2.localhost  
**Tags:** @regression @admin-stores @admin @requires-data

#### Scenario 2: Store-scoped setting override
**Given:** Two stores configured  
**When:** Admin sets different catalog setting per store on settings page  
**Then:** Each storefront reflects its store-specific setting  
**Test Data:** Store-specific CatalogSettings value  
**Tags:** @regression @admin-stores @admin @requires-data

#### Scenario 3: Enable store closed mode
**Given:** Admin on General settings  
**When:** Admin enables Store closed and saves  
**Then:** Storefront displays `/storeclosed` page for guests  
**Test Data:** StoreClosed = true  
**Tags:** @regression @admin-stores @admin @requires-data

#### Scenario 4: Map product to specific store
**Given:** Multi-store enabled; product exists  
**When:** Admin limits product to Store 2 only via Limited to stores  
**Then:** Product visible only on Store 2 storefront  
**Test Data:** Product ID; Store 2 mapping  
**Tags:** @regression @admin-stores @admin @requires-data

---

### MODULE: Language & Localization
**Base URL:** `/admin/language/list`, `/admin/language/edit/{id}`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Add new language
**Given:** Admin has language management permission  
**When:** Admin adds language "Deutsch" with culture de-DE on `/admin/language/create`  
**Then:** Language appears in list and storefront language selector  
**Test Data:** Name: Deutsch; Language culture: de-DE; Published: true  
**Tags:** @regression @admin-language @admin @requires-data

#### Scenario 2: Edit locale resource string
**Given:** Language exists  
**When:** Admin searches resource key "Account.Login" and updates value on language edit Resources tab  
**Then:** Storefront login page displays updated translated text when language selected  
**Test Data:** Resource: Account.Login; new value: "Anmelden"  
**Tags:** @regression @admin-language @admin @requires-data

#### Scenario 3: Export language resources to XML
**Given:** Language with resources configured  
**When:** Admin exports language XML from language list  
**Then:** XML file downloads with locale string resources  
**Test Data:** Language ID  
**Tags:** @regression @admin-language @admin @requires-data

#### Scenario 4: Switch storefront language verifies translation
**Given:** Secondary language with translated homepage resource  
**When:** User switches language via `/changelanguage/{langid}`  
**Then:** Page content displays in selected language  
**Test Data:** Language ID for Deutsch  
**Tags:** @regression @admin-language @guest @requires-data

---

### MODULE: Currency Management
**Base URL:** `/admin/currency/list`, `/admin/currency/edit/{id}`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Add secondary currency
**Given:** Admin has currency management permission  
**When:** Admin adds EUR currency with exchange rate on `/admin/currency/create`  
**Then:** EUR appears in currency list and storefront selector  
**Test Data:** Name: Euro; Code: EUR; Rate: 0.92  
**Tags:** @regression @admin-currency @admin @requires-data

#### Scenario 2: Update exchange rate manually
**Given:** EUR currency exists  
**When:** Admin updates exchange rate to 0.95 on currency edit page  
**Then:** Storefront prices in EUR reflect new conversion rate  
**Test Data:** EUR rate: 0.95  
**Tags:** @regression @admin-currency @admin @requires-data

#### Scenario 3: Set primary store currency
**Given:** Multiple currencies exist  
**When:** Admin marks USD as primary exchange rate currency  
**Then:** All conversions calculate relative to USD  
**Test Data:** Primary currency: USD  
**Tags:** @regression @admin-currency @admin @requires-data

#### Scenario 4: Live exchange rate update task
**Given:** ECB exchange rate provider enabled  
**When:** Admin runs Update currency exchange rates scheduled task  
**Then:** Currency rates updated from ECB feed  
**Test Data:** Scheduled task: UpdateExchangeRateTask  
**Tags:** @regression @admin-currency @admin @requires-data

---

### MODULE: CMS Topics Admin
**Base URL:** `/admin/topic/list`, `/admin/topic/create`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Create CMS topic page
**Given:** Admin has topic create permission  
**When:** Admin creates topic "E2E Terms" with body HTML on `/admin/topic/create`  
**Then:** Topic appears in list and on storefront at SEO URL  
**Test Data:** Title: E2E Terms; System name: E2ETerms; SEO: e2e-terms  
**Tags:** @regression @admin-topics @admin @requires-data

#### Scenario 2: Edit topic content
**Given:** Topic E2ETerms exists  
**When:** Admin updates HTML body and saves  
**Then:** Storefront topic page reflects updated content  
**Test Data:** Updated body text  
**Tags:** @regression @admin-topics @admin @requires-data

#### Scenario 3: Password-protect topic from admin
**Given:** Topic exists  
**When:** Admin enables password protection with password on topic edit  
**Then:** Storefront topic requires password via `Topic/Authenticate`  
**Test Data:** Password: AdminSetPass123  
**Tags:** @regression @admin-topics @admin @requires-data

#### Scenario 4: Delete topic
**Given:** Test topic exists  
**When:** Admin deletes topic  
**Then:** Topic URL returns 404 on storefront  
**Test Data:** Deletable topic ID  
**Tags:** @regression @admin-topics @admin @requires-data

---

### MODULE: Email & Message Templates
**Base URL:** `/admin/messagetemplate/list`, `/admin/emailaccount/list`, `/admin/queuedemail/list`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Edit order placed message template
**Given:** "Order placed" message template exists  
**When:** Admin edits email subject and body on `/admin/messagetemplate/edit/{id}`  
**Then:** Subsequent order emails use updated template content  
**Test Data:** Template: OrderPlaced.CustomerNotification  
**Tags:** @regression @admin-email @admin @requires-data

#### Scenario 2: Configure SMTP email account
**Given:** Admin on `/admin/emailaccount/create`  
**When:** Admin enters SMTP host, port, credentials and saves  
**Then:** Email account available for sending queued emails  
**Test Data:** Host: smtp.test.example.com; Port: 587; Email: store@example.com  
**Tags:** @regression @admin-email @admin @requires-data

#### Scenario 3: View queued emails after order placement
**Given:** Order placed with active email templates  
**When:** Admin opens `/admin/queuedemail/list`  
**Then:** Order confirmation email appears in queue with Pending/Sent status  
**Test Data:** Recent order ID  
**Tags:** @regression @admin-email @admin @requires-data

#### Scenario 4: Send test email from message template
**Given:** Message template edit page open  
**When:** Admin sends test email to test@example.com  
**Then:** Test email queued or sent successfully  
**Test Data:** Test recipient: test@example.com  
**Tags:** @regression @admin-email @admin @requires-data

---

### MODULE: Plugin Management
**Base URL:** `/admin/plugin/list`, `/admin/plugin/install/{systemName}`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: View installed plugins list
**Given:** Admin authenticated  
**When:** Admin navigates to `/admin/plugin/list`  
**Then:** All installed plugins grouped by type with version and configure links  
**Test Data:** N/A  
**Tags:** @regression @admin-plugins @admin @requires-data

#### Scenario 2: Install local plugin from list
**Given:** Uninstalled plugin package exists in Plugins folder  
**When:** Admin clicks Install on plugin list (`Plugin/Install`)  
**Then:** Plugin status changes to Installed  
**Test Data:** Plugin system name available in drop folder  
**Tags:** @regression @admin-plugins @admin @requires-data

#### Scenario 3: Configure widget plugin
**Given:** Swiper widget plugin installed  
**When:** Admin opens configure page and adds slide with picture  
**Then:** Homepage slider displays configured slide  
**Test Data:** Swiper slide title: E2E Promo Slide  
**Tags:** @regression @admin-plugins @admin @requires-data

#### Scenario 4: Uninstall plugin
**Given:** Non-critical test plugin installed  
**When:** Admin uninstalls plugin from list  
**Then:** Plugin removed from active plugins and functionality disabled  
**Test Data:** Uninstallable plugin system name  
**Tags:** @regression @admin-plugins @admin @requires-data

---

### MODULE: Reports
**Base URL:** `/admin/report/salessummary`, `/admin/report/bestsellers`, `/admin/report/lowstock`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Run sales summary report
**Given:** Completed orders exist in date range  
**When:** Admin runs Sales summary report with last 7 days filter  
**Then:** Report displays order count, revenue, and profit summary  
**Test Data:** Date range: last 7 days  
**Tags:** @regression @admin-reports @admin @requires-data

#### Scenario 2: Run low stock report
**Given:** Products exist below minimum stock quantity  
**When:** Admin navigates to `/admin/report/lowstock`  
**Then:** Report lists products with stock at or below minimum  
**Test Data:** Product with qty below MinStockQuantity  
**Tags:** @regression @admin-reports @admin @requires-data

#### Scenario 3: Run bestsellers report by quantity
**Given:** Store has order history  
**When:** Admin runs Bestsellers report sorted by quantity  
**Then:** Top products by units sold are listed  
**Test Data:** Date range: last 30 days  
**Tags:** @regression @admin-reports @admin @requires-data

#### Scenario 4: Registered customers report
**Given:** Customer registrations exist  
**When:** Admin runs Registered customers report  
**Then:** Report shows registration counts by date range  
**Test Data:** Date range: last 30 days  
**Tags:** @regression @admin-reports @admin @requires-data

---

### MODULE: Import / Export (Products)
**Base URL:** `/admin/product/exportexcel`, `/admin/product/importexcel`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Export all products to Excel
**Given:** Products exist; admin has export permission  
**When:** Admin clicks Export to Excel on `/admin/product/list` (`ExportExcelAll`)  
**Then:** XLSX file downloads containing product data  
**Test Data:** N/A  
**Tags:** @regression @admin-import-export @admin @requires-data

#### Scenario 2: Export selected products to Excel
**Given:** Multiple products in list  
**When:** Admin selects 2 products and clicks Export selected (`ExportExcelSelected`)  
**Then:** XLSX contains only selected products  
**Test Data:** 2 selected product IDs  
**Tags:** @regression @admin-import-export @admin @requires-data

#### Scenario 3: Import products from Excel
**Given:** Valid product import XLSX prepared  
**When:** Admin uploads file on import page (`ImportFromXlsx`)  
**Then:** New/updated products appear in catalog per import file  
**Test Data:** Import file: products-import-e2e.xlsx with SKU IMP-001  
**Tags:** @regression @admin-import-export @admin @requires-data

#### Scenario 4: Import fails with invalid Excel format
**Given:** Admin on product import page  
**When:** Admin uploads non-Excel or corrupted file  
**Then:** Error message displayed; no products imported  
**Test Data:** Invalid file: not-excel.txt  
**Tags:** @regression @admin-import-export @admin

---

### MODULE: ACL & Role Permissions
**Base URL:** `/admin/customerrole/list`, `/admin/security/permissions`  
**Priority:** Medium  
**User Role(s):** Admin

#### Scenario 1: Create custom customer role with limited permissions
**Given:** Admin has customer role management permission  
**When:** Admin creates role "Catalog Viewer" with only Products.View permission  
**Then:** Role appears in customer role list  
**Test Data:** Role name: Catalog Viewer  
**Tags:** @regression @admin-acl @admin @requires-data

#### Scenario 2: User with limited role denied order management
**Given:** Admin user assigned Catalog Viewer role only (Administrators removed)  
**When:** User attempts to access `/admin/order/list`  
**Then:** Access denied message or redirect occurs  
**Test Data:** Limited-permission admin user  
**Tags:** @regression @admin-acl @admin @requires-data

#### Scenario 3: Grant order view permission enables order list access
**Given:** Custom role with Orders.View permission  
**When:** Admin user with role navigates to `/admin/order/list`  
**Then:** Order list page loads successfully  
**Test Data:** Role with Orders.View permission  
**Tags:** @regression @admin-acl @admin @requires-data

#### Scenario 4: System Administrator role cannot be deleted
**Given:** Administrators system role  
**When:** Admin attempts to delete Administrators role  
**Then:** Delete is prevented with error message  
**Test Data:** System role: Administrators  
**Tags:** @regression @admin-acl @admin @requires-data

---

### MODULE: Scheduled Tasks
**Base URL:** `/admin/scheduletask/list`  
**Priority:** Low  
**User Role(s):** Admin

#### Scenario 1: View scheduled tasks list
**Given:** Admin authenticated  
**When:** Admin navigates to `/admin/scheduletask/list`  
**Then:** All tasks shown with name, interval, last run, enabled status  
**Test Data:** N/A  
**Tags:** @regression @admin-schedule @admin @requires-data

#### Scenario 2: Run send emails task manually
**Given:** Queued emails pending; Send emails task enabled  
**When:** Admin clicks Run now on Send emails task (`ScheduleTask/RunNow`)  
**Then:** Task executes and queued emails move to Sent status  
**Test Data:** Pending queued email record  
**Tags:** @regression @admin-schedule @admin @requires-data

#### Scenario 3: Disable scheduled task prevents execution
**Given:** Clear cache task exists  
**When:** Admin sets task Enabled = false and saves  
**Then:** Task does not run on schedule until re-enabled  
**Test Data:** Task: ClearCacheTask; Enabled: false  
**Tags:** @regression @admin-schedule @admin @requires-data

---

*End of E2E Automation Scenarios — 50 modules, 247 scenarios*
