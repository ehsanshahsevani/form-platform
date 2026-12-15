# ADR-016: فرم پایهٔ پلتفرم و سفارشی‌سازی Tenant

- وضعیت: پذیرفته‌شده
- تاریخ: 2026-12-15

## زمینه

مدل اولیهٔ Forms تمام Formها و FormVersionها را به یک Tenant وصل می‌کرد و Submission نیز با قید مرکب به همان Tenant/Form/Version ارجاع می‌داد. نیاز جدید، فرم پایه‌ای است که Platform Admin می‌سازد، Tenantها آن را مصرف می‌کنند و هر Tenant می‌تواند نسخهٔ مستقل خود را منتشر کند. پاسخ هر بار همچنان متعلق به Tenant پاسخ‌دهنده است.

## تصمیم

از جدول‌های موجود `Forms`, `FormVersions` و `Submissions` استفاده می‌شود تا چرخهٔ نسخه‌بندی فعلی حفظ شود:

- فرم پایه با `TenantId = null` و زوج `Namespace + LocationKey` در Forms ذخیره می‌شود؛ برای آن Tenant ساختگی ساخته نمی‌شود.
- فرم‌های معمولی و سفارشی‌سازی‌ها `TenantId` واقعی دارند. سفارشی‌سازی، `BaseFormId` و `BaseFormVersionId` را برای ثبت مبدأ ذخیره می‌کند.
- سفارشی‌سازی با کپی کامل Schema نسخهٔ پایهٔ منتشرشده ساخته می‌شود. بعد از ایجاد کپی، تغییر نسخهٔ پایه روی آن اثر نمی‌گذارد.
- تا زمانی که سفارشی‌سازی Tenant نسخهٔ منتشرشده ندارد، Runtime نسخهٔ پایهٔ فعال را برمی‌گرداند. پس از انتشار نسخهٔ Tenant، Runtime از آن استفاده می‌کند.
- یکتایی فرم پایه با ایندکس یکتای فیلترشده روی Namespace/LocationKey و یکتایی سفارشی‌سازی با ایندکس یکتای فیلترشده روی TenantId/Namespace/LocationKey اعمال می‌شود.
- Platform Admin از مسیرهای مستقل `/api/v1/platform/forms` فرم پایه را ایجاد، نسخه‌بندی و منتشر می‌کند. Tenant Admin فقط می‌تواند فهرست فرم‌های پایهٔ منتشرشده را ببیند و برای Tenant جاری کپی بسازد.
- Runtime با FormId یا `Namespace + LocationKey` فرم مؤثر را resolve می‌کند. کلیدهای جایگاه صرفاً lookup هستند؛ Tenant از توکن معتبر پاسخ‌دهنده تعیین می‌شود.
- Submission دارای TenantId پاسخ‌دهنده و FormId/FormVersionId نسخهٔ مؤثر است. ارجاع مرکب FormId/FormVersionId به نسخه متصل است و Tenant پاسخ‌دهنده را جدا نگه می‌دارد؛ شناسه‌های Form و Version در کل سیستم یکتا هستند و Tenant ساختگی لازم نیست.
- مسیر Runtime نیازمند توکن پاسخ‌دهندهٔ معتبر است؛ `form.runtime.access` برای دریافت و `submission.create` برای ثبت لازم‌اند. نقش مدیریتی برای پاسخ‌دهنده لازم نیست.
- فرم‌های Public قدیمی و مسیرهای ناشناس آن برای فرم‌های Tenant موجود باقی می‌مانند. فرم پایه از مسیر Public استفاده نمی‌کند و نسخه‌های آن با `AuthenticatedIntegration` ساخته می‌شوند.

## Migration

Migration FluentMigrator جدید TenantId فرم‌ها و نسخه‌ها را nullable می‌کند، کلید جایگاه و مبدأ سفارشی‌سازی را اضافه می‌کند و قیود ارجاع Submission را از Tenant پاسخ‌دهنده جدا می‌کند. Migration با FluentMigrator DSL نوشته شده است و برای انتقال داده‌های موجود به backfill دست‌نویس نیاز ندارد.

## پیامدها

- هر query مدیریتی Tenant باید فیلتر TenantId واقعی خودش را صریح حفظ کند؛ فرم‌های پلتفرمی فقط از مسیرهای موردنیاز قابل دسترسی‌اند.
- query filter سراسری Form/FormVersion فرم‌های بدون Tenant را برای resolve Runtime قابل مشاهده می‌کند؛ دسترسی به داده‌های Tenant دیگر همچنان با شرط Tenant و قیود Submission محدود است.
- PostgreSQL تنها provider پشتیبانی‌شده است. Migration باید با FluentMigrator DSL نوشته شود و پیش از استفاده از API روی دیتابیس اجرا شده باشد.
- Namespace و LocationKey به شکل lowercase ذخیره می‌شوند تا lookup بین providerهای دیتابیس رفتاری یکسان داشته باشد.
