# ماژول TenantManagement

TenantManagement مالک چرخهٔ Tenant، عضویت، نقش‌های Tenant، وضعیت عضویت و پرس‌وجوی عضویت است. هر عضویت `TenantId` را به `PlatformUserId` متصل می‌کند؛ اعتبارنامه یا وضعیت حساب Platform User جزو عضویت نیست.

نقش‌های اولیه `TenantAdmin` و `TenantMember` هستند. وضعیت عضویت `Invited`، `Active`، `Suspended` و `Revoked` را از هم جدا می‌کند. `PlatformAdmin` نقش Tenant نیست. یک Platform User می‌تواند هیچ عضویتی نداشته باشد یا عضو چند Tenant باشد.

مالک `ITenantMembershipReader`، `ITenantDirectoryReader` و DTOهای فهرست عضویت، بررسی دسترسی کاربر و خواندن وضعیت دسترس‌پذیری Tenant، پروژهٔ `TenantManagement.Contracts` است. این قراردادها موجودیت‌های Domain را افشا نمی‌کنند. Repository یا پیاده‌سازی پایگاه داده در این مرحله وجود ندارد.

TenantManagement Application می‌تواند برای اعتبارسنجی نشست Platform، بررسی مجوز سطح پلتفرم و درخواست توکن مدیریتی پس از تأیید scope از Identity Contracts استفاده کند. Identity به TenantManagement فراخوانی نمی‌زند و عضویت‌ها را بررسی نمی‌کند. Forms Infrastructure می‌تواند برای resolver فعلی خود قرارداد عمومی reader عضویت را مصرف کند.

پاسخ‌دهندگان اپلیکیشن‌های متصل خارج از این ماژول هستند و هویت و دسترسی آن‌ها در مرز Integration آینده مدیریت می‌شود. در این مرحله Infrastructure، EF Core، migration، اجرای دعوت یا سیاست دسترسی Runtime اضافه نمی‌شود.
