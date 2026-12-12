# قواعد وابستگی ماژول‌ها

```text
Identity.Domain -> Domain.Abstractions
Identity.Contracts -> بدون وابستگی به ماژول‌ها
Identity.Application -> Identity.Domain، Identity.Contracts، Application.Abstractions

TenantManagement.Domain -> Domain.Abstractions
TenantManagement.Contracts -> بدون وابستگی به ماژول‌ها
TenantManagement.Application -> TenantManagement.Domain، TenantManagement.Contracts،
                               Identity.Contracts، Application.Abstractions

Integration.Domain -> Domain.Abstractions
Integration.Contracts -> بدون وابستگی به ماژول‌ها
Integration.Application -> Integration.Domain، Integration.Contracts،
                           TenantManagement.Contracts، Application.Abstractions

Forms.Infrastructure -> Forms.Application، Forms.Domain، انتزاع‌های مشترک،
                        TenantManagement.Contracts
API Host -> ترکیب ماژول Forms، قراردادهای عمومی و TenantManagement.Contracts
```

Identity هیچ ارجاعی به TenantManagement یا Forms ندارد. TenantManagement Application فقط برای اعتبارسنجی بلیت نشست، خواندن نقش پلتفرم و درخواست توکن از Identity Contracts استفاده می‌کند؛ به Identity Domain یا Application وابسته نیست. TenantManagement Domain وابستگی Identity ندارد. مالک `ITenantMembershipReader`، TenantManagement Contracts است و Forms Infrastructure برای حل Tenant احرازشدهٔ فعلی آن را مصرف می‌کند. `ITenantContext` و نتیجه‌های resolver مشترک در BuildingBlocks می‌مانند.

در این فازها پروژهٔ Infrastructure برای Identity، TenantManagement یا Integration نداریم. Integration به پیاده‌سازی Identity یا Forms وابسته نیست و Forms/Runtime نیز به پیاده‌سازی Integration وابستگی ندارد؛ بنابراین چرخهٔ وابستگی ایجاد نشده است. هویت پاسخ‌دهندهٔ خارجی و اعتبارنامهٔ Integration در Identity مدل نمی‌شود.
