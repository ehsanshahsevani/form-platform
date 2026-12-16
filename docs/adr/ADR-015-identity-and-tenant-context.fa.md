# ADR-015: هویت داخلی پلتفرم و مرز مجوزدهی Tenant

- وضعیت: پذیرفته‌شده

## زمینه

محیط مدیریت به احراز هویت کاربر داخلی و مجوزدهی محدود به Tenant نیاز دارد. Forms از قبل زمینهٔ مشترک Tenant را مصرف می‌کند. پلتفرم باید مدیرانی را هم پشتیبانی کند که ممکن است عضو هیچ Tenant نباشند و پاسخ‌دهندگان خارجی نباید به حساب FormPlatform نیاز داشته باشند.

## تصمیم

- Identity فقط Platform User داخلی را مدل می‌کند و مالک اعتبارنامه، چرخهٔ حساب، نشست و قراردادهای چرخهٔ توکن است.
- TenantManagement مالک Tenant، عضویت، نقش Tenant، وضعیت عضویت و قرارداد پرس‌وجوی عضویت است.
- Identity به TenantManagement یا Forms وابسته نیست. TenantManagement Application پس از مجاز دانستن scope درخواستی می‌تواند برای اعتبارسنجی بلیت نشست، خواندن نقش پلتفرم و صدور توکن از Identity Contracts استفاده کند.
- توکن مدیریتی می‌تواند tenant-scoped با یک `tenant_id` انتخاب‌شده یا platform-scoped بدون `tenant_id` باشد. `PlatformAdmin` هرگز عضویت Tenant محسوب نمی‌شود.
- Forms Infrastructure قرارداد `ITenantMembershipReader` را از TenantManagement Contracts مصرف می‌کند. `ITenantContext` مشترک در BuildingBlocks باقی می‌ماند.
- پاسخ‌دهندگان خارجی و اعتبارنامه‌های Integration خارج از Identity و متعلق به مرز Integration آینده هستند.
- این مرحله فقط Domain، Application، Contracts و تست معماری را اضافه می‌کند. Endpoint احراز هویت، ذخیره‌سازی، EF، migration، hash رمز، پیاده‌سازی JWT و OIDC به مراحل بعد موکول می‌شوند.

## پیامدها

جهت وابستگی‌ها بدون چرخه می‌ماند و Identity مستقل از provider است. Platform User می‌تواند بدون عضویت Tenant وجود داشته باشد. پاسخ‌دهندهٔ اپلیکیشن متصل مستقل از ورود FormPlatform باقی می‌ماند. عمر توکن و سیاست ذخیره‌سازی تصمیم‌های قابل تنظیم پیاده‌سازی هستند و در Domain ثابت نمی‌شوند.

## وضعیت پیاده‌سازی کنونی

این ADR مرز هویت پاسخ‌دهندگان را همچنان معتبر تعریف می‌کند: پاسخ‌دهندهٔ Runtime PlatformUser نمی‌شود. در پیاده‌سازی بعدی، مدیر خارجی Labrator برای اعمال نقش محلی به یک PlatformUser وصل می‌شود و زوج `(issuer, sub)` در Identity نگهداری می‌شود. این پیوند حساب مدیریتی محلی را به وجود می‌آورد، اما هویت Runtime پاسخ‌دهنده را تغییر نمی‌دهد. اعتبارسنجی JWT و مجوز Integration در Integration، عضویت در TenantManagement و بررسی نقش فرم در فیلترهای محلی باقی می‌مانند. جزئیات در [مستند اتصال هویت خارجی](../External-Identity-Provisioning.fa.md) است.
