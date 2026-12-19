# قرارداد API برای تیم فرانت‌اند

برای راهنمای مرحله‌به‌مرحلهٔ فرم‌ساز، ورژن‌ها، Field Typeها و Runtime به [راهنمای Form Builder](Form-Builder-Frontend-Guide.fa.md) مراجعه کنید.

Base URL پروفایل HTTP محلی `http://127.0.0.1:5080` است؛ پروفایل HTTPS از `https://127.0.0.1:7081` استفاده می‌کند. این پورت‌ها در `src/Presentation/FormPlatform.Api/Properties/launchSettings.json` تنظیم شده‌اند. Scalar API Reference در `/scalar` و OpenAPI JSON در `/swagger/v1/swagger.json` ارائه می‌شود.

## قالب مشترک خطاهای API

خطاهای API با قالب Problem Details برمی‌گردند. کلاینت می‌تواند `status` و `code` را برای تصمیم‌گیری بخواند؛ `title` و `detail` برای نمایش هستند. `errors` همیشه آرایه است و برای خطاهای جزئی، هر مورد `code`, `path`, `message` دارد. پاسخ‌های موفق envelope ندارند و DTO یا `204 No Content` برمی‌گردانند.

```json
{
  "type": "about:blank",
  "title": "The request is invalid.",
  "status": 400,
  "detail": "The form schema is invalid.",
  "instance": "/api/v1/forms/00000000-0000-0000-0000-000000000101/versions",
  "code": "Forms.InvalidSchema",
  "errors": [
    {
      "code": "field.type.unknown",
      "path": "pages[0].sections[0].fields[0].type",
      "message": "The field type is not supported."
    }
  ]
}
```

Exceptionهای پیش‌بینی‌نشده با `500` و `code: internal.error` برمی‌گردند؛ متن و جزئیات فنی exception فقط در لاگ می‌مانند. مسیر OAuth یعنی `POST /connect/token` استثنای قراردادی است و خطا را با `error` و `error_description` طبق فرمت Token Exchange می‌دهد.

## احراز هویت و انتخاب دسترسی

| متد | مسیر | ورود | کاربرد |
|---|---|---|---|
| `POST` | `/api/v1/identity/login/password` | ناشناس | ورود با شماره موبایل و رمز |
| `POST` | `/api/v1/identity/login/otp/request` | ناشناس | درخواست OTP |
| `POST` | `/api/v1/identity/login/otp/verify` | ناشناس | تأیید OTP و دریافت Selection Ticket |
| `POST` | `/api/v1/identity/password-recovery/otp/request` | ناشناس | درخواست OTP بازیابی رمز |
| `POST` | `/api/v1/identity/password-recovery` | ناشناس | تعیین رمز جدید با OTP معتبر |
| `POST` | `/api/v1/identity/refresh` | Refresh Token | چرخش نشست |
| `POST` | `/api/v1/identity/logout` | Bearer | خروج از نشست جاری |
| `POST` | `/api/v1/identity/logout-all` | Bearer | خروج از همهٔ نشست‌ها |
| `POST` | `/api/v1/identity/password/change` | Bearer | تغییر رمز |
| `GET` | `/api/v1/identity/me` | Bearer | اطلاعات کاربر فعلی |
| `POST` | `/api/v1/tenant-access/available` | Selection Ticket در Body | فهرست عضویت‌های فعال و دعوت‌های در انتظار |
| `POST` | `/api/v1/tenant-access/select` | Selection Ticket در Body | صدور توکن با Tenant فعال |
| `POST` | `/api/v1/tenant-access/select-platform` | Selection Ticket در Body | صدور توکن Platform Scope برای Platform Admin |
| `POST` | `/api/v1/tenant-access/accept-invitation` | Selection Ticket در Body | پذیرش دعوت عضویت و دریافت توکن Tenant-scoped |

برای بازیابی رمز ابتدا شماره را به `/password-recovery/otp/request` بفرستید. پاسخ شامل `challengeId` و زمان انقضاست؛ برای تکمیل، `challengeId`، `phoneNumber`، `code` و `newPassword` را به `/password-recovery` ارسال کنید. در Development ممکن است کد آزمایشی در پاسخ اول باشد؛ این رفتار در Production وجود ندارد.

```json
{
  "phoneNumber": "9172033053"
}
```

```json
{
  "challengeId": "00000000-0000-0000-0000-000000000001",
  "phoneNumber": "9172033053",
  "code": "123456",
  "newPassword": "<new-password>"
}
```

نمونه پذیرش دعوت:

```json
{
  "selectionTicket": "<selection-ticket>",
  "tenantId": "00000000-0000-0000-0000-000000000001"
}
```

## مدیریت Tenant و Membership

| متد | مسیر | دسترسی | کاربرد |
|---|---|---|---|
| `POST` | `/api/v1/platform/tenants` | Platform Admin | ساخت Tenant و عضویت Tenant Admin برای سازنده |
| `GET` | `/api/v1/platform/tenants` | Platform Admin | فهرست Tenantها |
| `GET` | `/api/v1/platform/tenants/{tenantId}` | Platform Admin | جزئیات Tenant |
| `PUT` | `/api/v1/platform/tenants/{tenantId}` | Platform Admin | تغییر نام Tenant؛ Code ثابت می‌ماند |
| `PUT` | `/api/v1/platform/tenants/{tenantId}/status` | Platform Admin | تغییر وضعیت Tenant |
| `GET` | `/api/v1/tenant-management/members` | Tenant Admin فعال | فهرست اعضای Tenant جاری |
| `GET` | `/api/v1/tenant-management/members/{membershipId}` | Tenant Admin فعال | جزئیات عضویت در Tenant جاری؛ عضویت Tenant دیگر `404` می‌دهد |
| `POST` | `/api/v1/tenant-management/members/invitations` | Tenant Admin فعال | دعوت حساب موجود با شماره موبایل |
| `PUT` | `/api/v1/tenant-management/members/{membershipId}/role` | Tenant Admin فعال | تغییر نقش Tenant |
| `PUT` | `/api/v1/tenant-management/members/{membershipId}/status` | Tenant Admin فعال | فعال‌سازی، تعلیق یا لغو عضویت |

دعوت عمومی یا ساخت حساب از راه دعوت در این نسخه وجود ندارد. شماره باید متعلق به حساب فعال موجود باشد؛ کاربر پذیرش را با Selection Ticket انجام می‌دهد.

نمونه ساخت Tenant:

```json
{
  "code": "acme",
  "name": "شرکت نمونه"
}
```

نمونه دعوت کاربر موجود:

```json
{
  "phoneNumber": "9172033053",
  "role": "TenantMember"
}
```

مقادیر قابل قبول `role`: `TenantAdmin` و `TenantMember`. وضعیت عضویت با `Active`، `Suspended` یا `Revoked` تغییر می‌کند؛ عضویت `Revoked` برگشت‌پذیر نیست. حذف یا تنزل آخرین Tenant Admin فعال با `409` رد می‌شود.

نمونهٔ ورود:

```json
{
  "phoneNumber": "09123456789",
  "password": "<password>"
}
```

درخواست OTP از DTOهای `AuthenticationContracts.cs` استفاده می‌کند. پاسخ Development ممکن است `developmentCode` داشته باشد؛ این فیلد در Production ارائه نمی‌شود و نباید رابط کاربری بر وجود آن تکیه کند.

Tenant Ticket را یک‌بارمصرف فرض کنید. پاسخ `/available` وضعیت `Active` یا `Invited` هر Tenant را در فیلد `status` می‌دهد. پس از دریافت Tenantها، برای ورود به Tenant فعال این Body ارسال می‌شود:

```json
{
  "selectionTicket": "<selection-ticket>",
  "tenantId": "00000000-0000-0000-0000-000000000001"
}
```

توکن انتخاب‌شده را با `Authorization: Bearer <accessToken>` بفرستید. `tenant_id` را از توکن/پاسخ معتبر بگیرید؛ شناسهٔ دلخواه در Header مجوز ایجاد نمی‌کند.

## ساخت فرم و نسخه

| متد | مسیر | دسترسی | کاربرد |
|---|---|---|---|
| `POST` | `/api/v1/forms` | Tenant Admin؛ در Development هدر Tenant مجاز است | ساخت Form |
| `GET` | `/api/v1/forms` | Tenant Admin | فهرست Formها |
| `GET` | `/api/v1/forms/available` | Tenant Admin | فرم‌های پایهٔ منتشرشدهٔ قابل استفاده |
| `POST` | `/api/v1/forms/platform/{platformFormId}/customization` | Tenant Admin | ساخت کپی مستقل برای Tenant جاری |
| `GET` | `/api/v1/forms/{formId}` | Tenant Admin | جزئیات Form |
| `POST` | `/api/v1/forms/{formId}/versions` | Tenant Admin | ساخت Draft Version |
| `GET` | `/api/v1/forms/{formId}/versions/{versionId}` | Tenant Admin | خواندن نسخه |
| `PUT` | `/api/v1/forms/{formId}/versions/{versionId}` | Tenant Admin | ویرایش Schema نسخهٔ Draft |
| `POST` | `/api/v1/forms/{formId}/versions/{versionId}/publish` | Tenant Admin | اعتبارسنجی و انتشار |
| `GET` | `/api/v1/forms/{formId}/submissions` | Tenant Admin | فهرست Submissionهای Tenant |
| `GET` | `/api/v1/field-types` | عمومی | فهرست نوع فیلدهای فعال |

مدیر پلتفرم فرم پایه را زیر `/api/v1/platform/forms` با نقش `PlatformAdmin` مدیریت می‌کند. `POST /api/v1/platform/forms` با `CreatePlatformFormRequest` فرم را می‌سازد؛ سپس با `POST /{formId}/versions`, `PUT /{formId}/versions/{versionId}` و `POST /{formId}/versions/{versionId}/publish` نسخه را مدیریت و منتشر می‌کند. فرم پایه `TenantId` ندارد. برای هر `Namespace + LocationKey` یک فرم پایه وجود دارد و هر Tenant حداکثر یک سفارشی‌سازی دارد.

Tenant بدون سفارشی‌سازی از نسخهٔ پایهٔ منتشرشده استفاده می‌کند. ایجاد سفارشی‌سازی، نسخهٔ پایهٔ منتشرشده را در یک Form متعلق به Tenant کپی می‌کند؛ تا انتشار نسخهٔ سفارشی Runtime همچنان نسخهٔ پایه را می‌دهد. بعد از انتشار سفارشی‌سازی، نسخهٔ Tenant مستقل است.

ساخت Form:

```json
{
  "code": "contact",
  "name": "Contact form",
  "description": "Public contact form"
}
```

ساخت نسخهٔ Public:

```json
{
  "accessMode": "Public",
  "schema": "{\"schemaVersion\":2,\"metadata\":{\"title\":\"Contact\"},\"pages\":[{\"id\":\"main\",\"title\":\"Contact\",\"sections\":[{\"id\":\"details\",\"title\":\"Details\",\"fields\":[{\"id\":\"name\",\"type\":\"text\",\"name\":\"name\",\"label\":\"Name\",\"configVersion\":1,\"config\":{\"required\":true}}]}]}]}"
}
```

`accessMode` یکی از `Public` یا `AuthenticatedIntegration` است؛ پیش‌فرض `AuthenticatedIntegration` است. Schema در این DTO به شکل رشتهٔ JSON ارسال می‌شود. پس از انتشار، Schema و Access Mode همان نسخه تغییرپذیر نیستند. انتشار، Form را Active می‌کند.

## Runtime و Submission

### فرم Public

| متد | مسیر | دسترسی |
|---|---|---|
| `GET` | `/api/v1/public/runtime/forms/{formId}/versions/{versionId}` | ناشناس |
| `POST` | `/api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions` | ناشناس |

### فرم AuthenticatedIntegration

| متد | مسیر | دسترسی |
|---|---|---|
| `GET` | `/api/v1/runtime/forms/{formId}/versions/{versionId}` | Bearer توکن Runtime با Scope `form.runtime.access` |
| `GET` | `/api/v1/runtime/forms/{formId}` | Bearer توکن Runtime با Scope `form.runtime.access` |
| `GET` | `/api/v1/runtime/forms/resolve?namespace={namespace}&locationKey={locationKey}` | Bearer توکن Runtime با Scope `form.runtime.access` |
| `POST` | `/api/v1/runtime/forms/{formId}/versions/{versionId}/submissions` | Bearer توکن Runtime با Scope `submission.create` |
| `GET` | `/api/v1/runtime/submissions/{submissionId}` | Bearer با Scope `submission.read` یا Tenant Admin فعال |

نمونهٔ Body ثبت:

```json
{
  "data": {
    "name": "Ada"
  }
}
```

موفقیت، `201 Created` و `SubmissionResponse` برمی‌گرداند. در Public، فیلدهای `externalSubjectId`, `integrationId`, `issuer` تهی هستند. در Integration، این مقادیر از توکن اعتبارسنجی‌شده استخراج می‌شوند و ورودی Body برای آن‌ها وجود ندارد.

پاسخ‌دهنده برای مسیرهای Runtime به نقش مدیریتی نیاز ندارد؛ توکن معتبر و Scope عملیات کافی است. `Namespace + LocationKey` فقط lookup است و Tenant یا مجوز را تعیین نمی‌کند. Tenant پاسخ‌دهنده از context توکن گرفته می‌شود و Submission به Tenant و نسخهٔ دقیق مؤثر فرم متصل می‌ماند. فرم پایه از مسیر Public قابل دسترسی یا ارسال ناشناس نیست.

خطاهای مهم: `400` برای داده یا Schema نامعتبر، `401` برای توکن نامعتبر/غایب در مسیر محافظت‌شده، `403` برای Scope ناکافی، `404` برای Form/Version غیرقابل دسترسی، و `409` برای Transition نامعتبر یا تعارض هم‌زمانی. بدنهٔ خطا Problem Details است و ممکن است `errors` برای خطاهای فیلدی داشته باشد.

## Integration و Token Exchange

مدیریت Integration در `/api/v1/integrations` در Production به Tenant Admin فعال نیاز دارد؛ در Development، در صورت فعال‌بودن Resolver توسعه، Tenant Header آزمایشی نیز پذیرفته می‌شود. مدیریت اعضای Tenant هم همین استثنای Development را دارد. مسیرهای موجود:

| متد | مسیر | کاربرد |
|---|---|---|
| `POST` | `/api/v1/integrations` | ساخت Integration و دریافت Credential اولیه (Secret فقط همین بار نمایش داده می‌شود) |
| `GET` | `/api/v1/integrations` | فهرست Integrationهای Tenant جاری |
| `GET` | `/api/v1/integrations/{integrationId}` | جزئیات Integration متعلق به Tenant جاری |
| `PUT` | `/api/v1/integrations/{integrationId}` | تغییر نام |
| `PUT` | `/api/v1/integrations/{integrationId}/status` | وضعیت `Active`, `Disabled` یا `Revoked`؛ Revoked برگشت‌ناپذیر است |
| `PUT` | `/api/v1/integrations/{integrationId}/permissions` | جایگزینی کامل Permissionها با کدهای مجاز |
| `GET` / `POST` | `/api/v1/integrations/{integrationId}/credentials` | فهرست متادیتا یا صدور Credential تازه؛ Secret فقط در پاسخ صدور |
| `POST` | `/api/v1/integrations/{integrationId}/credentials/{credentialId}/rotate` | صدور Secret جدید و ابطال Credential قبلی در همان ذخیره‌سازی |
| `DELETE` | `/api/v1/integrations/{integrationId}/credentials/{credentialId}` | ابطال Credential |
| `GET` / `POST` | `/api/v1/integrations/{integrationId}/trusted-issuers` | خواندن/ثبت Issuer با کلید RSA، مرجع HS256 یا Metadata/JWKS ثبت‌شده |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}` | ویرایش Issuer، Audienceها، الگوریتم‌ها، کلیدها و endpoint مورداعتماد |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/status` | فعال/غیرفعال‌کردن Issuer |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/signing-keys` | جایگزینی کلیدهای ثبت‌شده |
| `PUT` | `/api/v1/integrations/{integrationId}/token-exchange` | فعال/غیرفعال‌کردن Token Exchange |
| `PUT` | `/api/v1/integrations/{integrationId}/direct-trust` | فعال/غیرفعال‌کردن Direct Trust |
| `POST` | `/connect/token` | Token Exchange با فرم-urlencoded و HTTP Basic |

برای Direct Trust نیز همین مسیرهای `/api/v1/runtime` استفاده می‌شوند. همراه Bearer access token خارجی، دو Header زیر لازم‌اند:

```http
X-Integration-Id: <integration-guid>
X-Integration-Audience: <registered-audience>
```

این Headerها فقط تنظیم مورد بررسی را انتخاب می‌کنند. API امضا، Issuer، Audience، عمر، token purpose، scope و وضعیت فعلی Integration/Tenant را بررسی می‌کند. توکن Direct Trust از نوع access token خارجی است و با توکن Management یا توکن FormPlatform صادرشده از Token Exchange جایگزین‌پذیر نیست.

`/connect/token` پارامترهای `grant_type`, `subject_token`, `subject_token_type`, `requested_token_type`, `audience`, `resource`, `scope` را می‌خواند. فرانت‌اند معمولاً نباید Client Secret را نگه‌داری یا با این مسیر کار کند؛ این جریان برای Backend سامانهٔ متصل است.

نمونهٔ ثبت Issuer با JWKS ثابت در URL تنظیم‌شده (Body درخواست از Client نهایی نمی‌آید و فقط Tenant Admin تنظیم می‌کند):

```json
{
  "issuer": "https://identity.example.test",
  "expectedAudiences": ["forms-api"],
  "allowedAlgorithms": ["RS256"],
  "trustedSigningKeys": [],
  "metadataAddress": null,
  "jwksUri": "https://identity.example.test/.well-known/jwks.json"
}
```

می‌توان به‌جای `jwksUri`، `metadataAddress` معتبر OIDC داد. Metadata باید همان `issuer` ثبت‌شده را برگرداند. هر دو URL باید HTTPS روی پورت 443 باشند؛ Redirect پذیرفته نمی‌شود و مقصد اتصال فقط IP عمومی است. برای HS256 مقدار `algorithm` برابر `HS256`، مقدار `publicKeyMaterial` رشتهٔ خالی و `secretReference` یک GUID یکتا است. secret متناظر را از Secret Store یا environment با مسیر `Authentication:ExternalHmacSecrets:{integrationId}:{secretReference}` به API بدهید؛ API آن را در پاسخ تنظیمات برنمی‌گرداند. اگر JWT فاقد `kid` است، برای Issuer فقط یک کلید HS256 ثبت کنید.

## وضعیت پیاده‌سازی و راستی‌آزمایی

قراردادهای Tenant/Membership و مسیر Direct Trust اکنون در API موجودند و Build شده‌اند؛ ۱۴ تست Unit مربوط به Tenant Management پاس شده‌اند، اما Endpointهای آن با SQL Server اجرا نشده‌اند. Direct Trust از Runtime routeها استفاده می‌کند؛ هدرهای `X-Integration-Id` و `X-Integration-Audience` لازم‌اند و Bearer باید JWT access token معتبر از Issuer/کلیدهای ثبت‌شده باشد. این مسیر هنوز در API واقعی یا E2E تأیید نشده است. به‌طور کلی ۱۷۳ تست غیر SQL پاس شده‌اند؛ Migrationهای SQL Server و E2E دیتابیسی هنوز تأیید نشده‌اند.

## نوع درخواست و پاسخ هر Endpoint

تمام مسیرها در این جدول relative به Base URL هستند. JSONها با `Content-Type: application/json` ارسال می‌شوند. برای GETها و درخواست‌هایی که DTO ندارند Body نفرستید. پاسخ DTOها با نام نوع C# واقعی درج شده‌اند؛ نام propertyها در JSON به camelCase تبدیل می‌شود.

| متد و مسیر | Content-Type / درخواست | پاسخ موفق |
|---|---|---|
| `POST /api/v1/identity/login/password` | JSON؛ `LoginRequest` | `200 LoginResponse` |
| `POST /api/v1/identity/login/otp/request` | JSON؛ `OtpRequest` | `200 OtpRequestResponse` |
| `POST /api/v1/identity/login/otp/verify` | JSON؛ `OtpVerificationRequest` | `200 LoginResponse` |
| `POST /api/v1/identity/password-recovery/otp/request` | JSON؛ `OtpRequest` | `200 OtpRequestResponse` |
| `POST /api/v1/identity/password-recovery` | JSON؛ `PasswordRecoveryRequest` | `204 No Content` |
| `POST /api/v1/identity/refresh` | JSON؛ `RefreshTokenRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/identity/logout` | بدون Body؛ Bearer | `204 No Content` |
| `POST /api/v1/identity/logout-all` | بدون Body؛ Bearer | `204 No Content` |
| `POST /api/v1/identity/password/change` | JSON؛ `PasswordChangeRequest`؛ Bearer | `204 No Content` |
| `GET /api/v1/identity/me` | بدون Body؛ Bearer | `200 CurrentPlatformUserResponse` |
| `POST /api/v1/tenant-access/available` | JSON؛ `SelectionTicketRequest` | `200 IReadOnlyList<TenantSelectionOption>` |
| `POST /api/v1/tenant-access/select` | JSON؛ `TenantSelectionRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/tenant-access/select-platform` | JSON؛ `PlatformScopeSelectionRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/tenant-access/accept-invitation` | JSON؛ `AcceptTenantInvitationRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/platform/tenants` | JSON؛ `CreateTenantRequest`؛ Platform Admin | `200 TenantResponse` |
| `GET /api/v1/platform/tenants` | بدون Body؛ Platform Admin | `200 IReadOnlyList<TenantResponse>` |
| `GET /api/v1/platform/tenants/{tenantId}` | بدون Body؛ Platform Admin | `200 TenantResponse` |
| `PUT /api/v1/platform/tenants/{tenantId}` | JSON؛ `UpdateTenantRequest`؛ Platform Admin | `200 TenantResponse` |
| `PUT /api/v1/platform/tenants/{tenantId}/status` | JSON؛ `ChangeTenantMemberStatusRequest`؛ Platform Admin | `200 TenantResponse` |
| `GET /api/v1/tenant-management/members` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<TenantMemberResponse>` |
| `GET /api/v1/tenant-management/members/{membershipId}` | بدون Body؛ Tenant Admin | `200 TenantMemberResponse` |
| `POST /api/v1/tenant-management/members/invitations` | JSON؛ `InviteTenantMemberRequest`؛ Tenant Admin | `200 TenantMemberResponse` |
| `PUT /api/v1/tenant-management/members/{membershipId}/role` | JSON؛ `ChangeTenantMemberRoleRequest`؛ Tenant Admin | `200 TenantMemberResponse` |
| `PUT /api/v1/tenant-management/members/{membershipId}/status` | JSON؛ `ChangeTenantMemberStatusRequest`؛ Tenant Admin | `200 TenantMemberResponse` |
| `POST /api/v1/platform/forms` | JSON؛ `CreatePlatformFormRequest`؛ Platform Admin | `201 FormResponse` با `tenantId: null` |
| `GET /api/v1/platform/forms` | بدون Body؛ Platform Admin | `200 IReadOnlyList<FormResponse>` |
| `GET /api/v1/platform/forms/{formId}` | بدون Body؛ Platform Admin | `200 FormResponse` |
| `GET /api/v1/platform/forms/{formId}/versions` | بدون Body؛ Platform Admin | `200 IReadOnlyList<VersionResponse>` |
| `POST /api/v1/platform/forms/{formId}/versions` | JSON؛ `CreatePlatformVersionRequest`؛ Platform Admin | `201 VersionResponse` |
| `PUT /api/v1/platform/forms/{formId}/versions/{versionId}` | JSON؛ `UpdateVersionRequest`؛ Platform Admin | `200 VersionResponse` |
| `POST /api/v1/platform/forms/{formId}/versions/{versionId}/publish` | بدون Body؛ Platform Admin | `200 VersionResponse` |
| `POST /api/v1/forms` | JSON؛ `CreateFormRequest`؛ Tenant Admin | `201 FormResponse` |
| `GET /api/v1/forms` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<FormResponse>` |
| `GET /api/v1/forms/available` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<FormResponse>` |
| `POST /api/v1/forms/platform/{platformFormId}/customization` | بدون Body؛ Tenant Admin | `201 FormResponse` |
| `GET /api/v1/forms/{formId}` | بدون Body؛ Tenant Admin | `200 FormResponse` |
| `GET /api/v1/forms/{formId}/versions/{versionId}` | بدون Body؛ Tenant Admin | `200 VersionResponse` |
| `POST /api/v1/forms/{formId}/versions` | JSON؛ `CreateVersionRequest`؛ Tenant Admin | `201 VersionResponse` |
| `PUT /api/v1/forms/{formId}/versions/{versionId}` | JSON؛ `UpdateVersionRequest`؛ Tenant Admin | `200 VersionResponse` |
| `POST /api/v1/forms/{formId}/versions/{versionId}/publish` | بدون Body؛ Tenant Admin | `200 VersionResponse` |
| `GET /api/v1/forms/{formId}/submissions` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<SubmissionResponse>` |
| `GET /api/v1/field-types` | بدون Body | `200 IReadOnlyList<FieldTypeResponse>` |
| `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` | بدون Body | `200 RuntimeFormResponse` |
| `POST /api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions` | JSON؛ `CreateSubmissionRequest` | `201 SubmissionResponse` |
| `GET /api/v1/runtime/forms/{formId}/versions/{versionId}` | بدون Body؛ Runtime Bearer یا Direct Trust headers | `200 RuntimeFormResponse` |
| `GET /api/v1/runtime/forms/{formId}` | بدون Body؛ Runtime Bearer یا Direct Trust headers؛ Scope `form.runtime.access` | `200 RuntimeFormResponse` |
| `GET /api/v1/runtime/forms/resolve?namespace={namespace}&locationKey={locationKey}` | بدون Body؛ Runtime Bearer یا Direct Trust headers؛ Scope `form.runtime.access` | `200 RuntimeFormResponse` |
| `POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions` | JSON؛ `CreateSubmissionRequest`؛ Runtime Bearer یا Direct Trust headers | `201 SubmissionResponse` |
| `GET /api/v1/runtime/submissions/{submissionId}` | بدون Body؛ Runtime Bearer یا Tenant Admin | `200 SubmissionResponse` |
| `GET /api/v1/integrations` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<IntegrationResponse>` |
| `POST /api/v1/integrations` | JSON؛ `CreateIntegrationRequest`؛ Tenant Admin | `201 IntegrationCreatedResponse` |
| `GET /api/v1/integrations/{integrationId}` | بدون Body؛ Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}` | JSON؛ `UpdateIntegrationRequest`؛ Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}/status` | JSON؛ `IntegrationStatusRequest`؛ Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}/permissions` | JSON؛ `ReplaceIntegrationPermissionsRequest`؛ Tenant Admin | `200 IntegrationResponse` |
| `GET /api/v1/integrations/{integrationId}/credentials` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<IntegrationCredentialDescriptor>` |
| `POST /api/v1/integrations/{integrationId}/credentials` | JSON؛ `IntegrationCredentialRequest`؛ Tenant Admin | `200 IntegrationCredentialIssue` |
| `POST /api/v1/integrations/{integrationId}/credentials/{credentialId}/rotate` | JSON؛ `IntegrationCredentialRequest`؛ Tenant Admin | `200 IntegrationCredentialIssue` |
| `DELETE /api/v1/integrations/{integrationId}/credentials/{credentialId}` | بدون Body؛ Tenant Admin | `204 No Content` |
| `GET /api/v1/integrations/{integrationId}/trusted-issuers` | بدون Body؛ Tenant Admin | `200 IReadOnlyList<TrustedIssuerConfigurationDto>` |
| `POST /api/v1/integrations/{integrationId}/trusted-issuers` | JSON؛ `RegisterTrustedIssuerRequest`؛ Tenant Admin | `201 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}` | JSON؛ `RegisterTrustedIssuerRequest`؛ Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/status` | JSON؛ `TrustedIssuerStatusRequest`؛ Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/signing-keys` | JSON؛ `IReadOnlyList<TrustedSigningKeyDto>`؛ Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/token-exchange` | JSON؛ `IntegrationFlowStatusRequest`؛ Tenant Admin | `204 No Content` |
| `PUT /api/v1/integrations/{integrationId}/direct-trust` | JSON؛ `IntegrationFlowStatusRequest`؛ Tenant Admin | `204 No Content` |
| `POST /connect/token` | `application/x-www-form-urlencoded`؛ استاندارد OAuth Token Exchange | `200 OAuthTokenExchangeResponse` |
| `GET /health` | بدون Body | `200 { "status": "healthy" }` |

### پاسخ‌های خطا و اعتبارسنجی

پاسخ خطا از نوع `application/problem+json` است. نگاشت عمومی شامل `400` درخواست/دادهٔ نامعتبر، `401` اعتبارنامه یا توکن نامعتبر، `403` دسترسی یا Scope ناکافی، `404` منبع ناموجود یا خارج از Tenant، `409` تعارض کد/وضعیت/آخرین مدیر، `429` محدودیت تلاش یا نرخ، `500` خطای پیش‌بینی‌نشده، و `503` نبود سرویس ارسال OTP است. پاسخ‌های Identity/Tenant کد خطا را در `code` قرار می‌دهند؛ Integration management ممکن است کد را در `title` برگرداند؛ اعتبارسنجی Schema/Submission در `errors` جزئیات دارد.

اعتبارسنجی وابسته به Endpoint: Password باید سیاست طول ۱۲ تا ۱۲۸ نویسه را رعایت کند؛ OTP باید برای شماره، Challenge و Purpose همان درخواست معتبر و منقضی‌نشده باشد؛ نقش و وضعیت عضویت باید از enumهای پشتیبانی‌شده باشند؛ Draft هنگام Publish با Schema Validator بررسی می‌شود؛ Submission فقط برای نسخهٔ Published و Access Mode متناظر پذیرفته می‌شود و داده باید با Schema آن نسخه سازگار باشد. Token Exchange علاوه بر پارامترهای فرم، Client Credential، نوع Grant/Token، Issuer، Audience/Resource، امضا، عمر و Scope ثبت‌شده را بررسی می‌کند.
