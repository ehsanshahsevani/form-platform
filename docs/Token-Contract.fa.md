# قرارداد توکن مدیریتی

این سند فقط claimها و مسئولیت‌ها را مشخص می‌کند. عمر توکن سیاست استقرار است و در Domain یا Contracts ثابت نمی‌شود.

| Claim | مفهوم |
| --- | --- |
| `sub` | شناسهٔ داخلی Platform User |
| `sid` | شناسهٔ نشست احراز هویت |
| `tenant_id` | شناسهٔ اختیاری Tenant انتخاب‌شده؛ در scope پلتفرم وجود ندارد |
| `iss`، `aud` | صادرکننده و مخاطب تنظیم‌شده |
| `iat`، `exp`، `jti` | زمان صدور، انقضا و شناسهٔ یکتای توکن |
| `token_purpose` | مقدار `management` برای توکن کاربر داخلی؛ APIهای Identity و مدیریت عمومی Tenant این مقدار را بررسی می‌کنند |
| `tenant_role` | نقش مربوط به Tenant انتخاب‌شده |
| `platform_role` | نقش سطح پلتفرم، مانند `PlatformAdmin` |
| `permission` | claim مجوز فقط در صورت نیاز طراحی آینده |

توکن مدیریتی tenant-scoped یک Tenant انتخاب‌شده را نشان می‌دهد و نیازمند بررسی عضویت فعال است. توکن platform-scoped `tenant_id` ندارد و به مجوز سطح پلتفرم نیاز دارد؛ برای `PlatformAdmin` عضویت Tenant ساختگی نسازید. claimهای نقش Tenant و پلتفرم جدا می‌مانند. اطلاعات پروفایل غیرضروری در توکن قرار نگیرد.

قرارداد صدور، refresh و ابطال نشست متعلق به Identity است. Refresh Token به‌صورت opaque و تصادفی تولید، به‌شکل hash در ذخیره‌سازی نگهداری، پس از استفادهٔ موفق چرخانده و به نشست متصل می‌شود. استفادهٔ دوباره از refresh token چرخانده‌شده نشست را باطل می‌کند. عمر Access Token و Refresh Token از تنظیمات Identity خوانده می‌شوند.

این قرارداد فقط claimهای توکن داخلی را تعریف می‌کند و قرارداد JWT خارجی نیست. توکن Labrator مقدار `token_purpose=external_respondent` دارد. Direct Trust آن را فقط برای Runtime، provisioning مدیران و مدیریت فرم‌های `/api/v1/forms` و `/api/v1/platform/forms` می‌پذیرد؛ این دسترسی به scope توکن، permission Integration، پیوند `(issuer, sub)` و نقش/عضویت محلی لازم وابسته است. این توکن مجوز مدیریت عمومی Tenant یا تنظیم Integration نمی‌دهد. توکن داخلی نیز جایگزین هویت پاسخ‌دهنده در Runtime نمی‌شود. جزئیات در [اتصال هویت خارجی](External-Identity-Provisioning.fa.md) آمده است.
