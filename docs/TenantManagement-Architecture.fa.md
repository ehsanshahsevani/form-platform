# ماژول TenantManagement

TenantManagement چرخهٔ Tenant، عضویت، نقش‌های Tenant و وضعیت عضویت را مدیریت می‌کند. هر عضویت `TenantId` را به `PlatformUserId` وصل می‌کند؛ اعتبارنامه و وضعیت حساب PlatformUser جزو عضویت نیست. نقش‌های عضویت `TenantAdmin` و `TenantMember` هستند؛ `PlatformAdmin` نقش جداگانهٔ سطح پلتفرم است. وضعیت عضویت می‌تواند `Invited`، `Active`، `Suspended` یا `Revoked` باشد.

قراردادهای `TenantManagement.Contracts` برای خواندن عضویت و Tenant به ماژول‌های دیگر وابستگی مستقیم به Domain نمی‌دهند. Infrastructure مسئول persistence و repositoryهاست. Forms API از membership filter برای محدودکردن عملیات فرم‌های Tenant استفاده می‌کند.

## ارتباط با هویت

TenantManagement پس از ورود داخلی با قراردادهای Identity بررسی می‌کند آیا PlatformUser عضو فعال Tenant است یا نقش `PlatformAdmin` دارد؛ سپس scope انتخاب‌شده به توکن مدیریتی تبدیل می‌شود. Identity عضویت Tenant را نمی‌خواند.

در اتصال Labrator، endpoint `/api/v1/provisioning/tenant-admin` از `lab_id` امضاشده به‌عنوان شناسهٔ Tenant استفاده می‌کند، Tenant را در صورت نبودن می‌سازد و عضویت کاربر محلی را به `TenantAdmin` فعال تبدیل می‌کند. اطلاعات حساب و پیوند خارجی در Identity ذخیره می‌شود؛ Tenant و عضویت در TenantManagement. این provisioning برای تکرار امن است.

مدیر Labrator پس از provisioning می‌تواند فرم‌های همان Tenant را مدیریت کند، چون Forms API نقش و عضویت محلی را بررسی می‌کند. endpointهای مدیریت Tenant و تنظیم Integration همچنان نیازمند توکن داخلی FormPlatform هستند؛ provisioning به مدیر Labrator دسترسی عمومی مدیریتی نمی‌دهد.

## پاسخ‌دهندگان اپلیکیشن‌های متصل

پاسخ‌دهندهٔ فرم عضو TenantManagement و PlatformUser نیست. Runtime هویت پاسخ‌دهنده را از token خارجی در مرز Integration می‌گیرد و Tenant را از Integration ثبت‌شده resolve می‌کند؛ پاسخ Submission به همان Tenant تعلق دارد. برای جزئیات Direct Trust و provisioning، [مستند اتصال هویت خارجی](External-Identity-Provisioning.fa.md) را ببینید.
