# Profile + Order Tracking + SMS/WhatsApp + Product Images (Backend فقط)

> تحذير: كل كود C# هنا **متكتب من غير ما يتعمله compile** (مفيش .NET SDK عندي).
> لو فيه error ابعتهولي.

## 1) الـ Username
- الـ UserName = الـ Email.
- الإيميل **مش بيتغير** في الـ Profile (تغييره يحتاج confirmation flow).

## 2) الملفات الجديدة (انسخها في نفس الـ folders)

| Layer | File |
|---|---|
| Core | Enums/NotificationChannel.cs |
| Domain | Entities/OrderStatusHistory.cs, Entities/Order.cs (استبدال كامل) |
| Service | Interfaces/IProfileService, IOrderNotifier, IFileStorage |
| Service | DTOs/Profile/ProfileDto.cs, Common/ImageUpload.cs |
| Service | Features/Profile/{GetProfile, UpdateProfile, ChangePassword} |
| Service | Features/Products/Commands/{CreateProductWithImages, AddProductImages} |
| Infrastructure | Identity/ApplicationUser.cs, ProfileService.cs |
| Infrastructure | Persistence/OrderStatusHistoryConfiguration.cs |
| Infrastructure | Background/BackgroundJobQueue.cs, BackgroundJobWorker.cs |
| Infrastructure | Email/QueuedEmailService.cs, EmailTemplates.cs, SmtpEmailService.cs (استبدال) |
| Infrastructure | Messaging/* (Twilio + Console) |
| Infrastructure | Notifications/OrderNotifier.cs |
| Infrastructure | Storage/LocalFileStorage.cs |
| API | Controllers/ProfileController.cs, AdminProductImagesController.cs (controller جديد، مش بيمس AdminProductsController بتاعك) |
| Tests | Domain.Tests/OrderTrackingTests.cs |

## 2.1) التعديلات على ملفات موجودة (اقرأ ملفات EDITS_*.md)
1. `Service/EDITS_Service.md` → IEmailService, OrderDto, OrderMapping, UpdateOrderStatusCommand, AdminCancel
2. `Infrastructure/Persistence/EDITS_OrderConfiguration_and_Repository.md`
3. `Infrastructure/Email/EDITS_ConsoleEmailService.md`
4. `Infrastructure/DependencyInjection_EDITS.md` ← الـ DI كله + appsettings
5. `API/Controllers/EDITS_AdminOrdersController.md` ← ship بياخد TrackingNumber/Carrier
6. `API/EDITS_Program.md` ← UseStaticFiles + nosniff

## 3) Migration
```
Add-Migration AddOrderTrackingProfileNotifications
Update-Database
```
بيضيف:
- Orders.TrackingNumber, Orders.Carrier
- جدول OrderStatusHistory
- AspNetUsers.NotificationChannel

الأوردرات القديمة مالهاش history (طبيعي).

## 4) الـ APIs

| Method | Route | Role | Body |
|---|---|---|---|
| GET | /api/profile | User | — |
| PUT | /api/profile | User | fullName, phoneNumber (+201001234567), notificationChannel: None/Sms/WhatsApp |
| POST | /api/profile/change-password | User | currentPassword, newPassword |
| GET | /api/orders/{id} | User | الرد فيه trackingNumber, carrier, history[] |
| POST | /api/admin/orders/{id}/ship | Admin | اختياري: trackingNumber, carrier |
| POST | /api/admin/products/with-images | Admin | multipart/form-data |
| POST | /api/admin/products/{id}/images | Admin | multipart، field اسمه images |

Create product form fields: `name, description, price, stock, categoryId, mainImageIndex, images` (images ممكن تتكرر).

مثال Postman: Body → form-data → `images` (type File) مرتين أو أكتر.

## 5) Flow

### تغيير الباسورد
```
Request → check current password
   ├─ غلط  → AccessFailed (lockout بعد 3 / 15 دقيقة)
   └─ صح   → ChangePassword → SecurityStamp يتغير → إيميل تنبيه (queue)
```
- الـ JWT القديم **بيفضل شغال** لحد ما يخلص (30 دقيقة). افترضت كده لأن جملتك كانت مقطوعة. لو عايز يتلغي فورًا قولي (محتاج security stamp check في JWT).

### Order tracking
```
Admin: Confirm/Ship/Deliver/Cancel
   → Order يسجل StatusHistory
   → SaveChanges
   → OrderNotifier (بعد الـ save)
        ├─ Job 1: Email
        └─ Job 2: SMS/WhatsApp (لو اختار channel وعنده رقم)
```
- كل Job مستقل: لو واحد فشل ميعيدش التاني.
- 3 محاولات (2s ثم 10s).

### رفع الصور
```
Controller (IFormFile) → ImageUpload (Stream)
→ Handler: يتأكد من النوع بالـ magic bytes (JPEG/PNG/WebP)
→ يحفظ الملفات wwwroot/uploads/products/{guid}.ext
→ DB save
   └─ لو فشل → يمسح الملفات (مفيش orphan files)
```
- الحد: 5MB للصورة، 8 صور للمنتج.
- SVG ممنوع (ممكن يشيل script).
- اسم الملف بيتولد من السيرفر (مش من اسم العميل).

## 6) Configuration

appsettings.json:
```json
"Messaging": { "Provider": "Console", "Twilio": { "WhatsAppFrom": "+14155238886" } }
```
في التطوير الرسالة بتتطبع في الـ log بس.

لـ Twilio، user-secrets:
```
dotnet user-secrets set "Messaging:Provider" "Twilio"
dotnet user-secrets set "Messaging:Twilio:AccountSid" "AC..."
dotnet user-secrets set "Messaging:Twilio:AuthToken" "..."
dotnet user-secrets set "Messaging:Twilio:SmsFrom" "+1..."
```

## 7) Assumptions لازم تراجعها
- `IUnitOfWork` فيه `Products` و `Categories` (`GetByIdAsync`) و `Products.AddAsync` — عدّل الأسماء حسب كودك.
- `Product.Images` فيها `IsMain` و `Count`.
- الـ `CreateProductCommand` القديم (JSON) سيبه زي ما هو. الجديد `CreateProductWithImagesCommand` جنبه.
- الـ repository عندك اسمه `IProdcutRepository` (الـ typo): لو `uow.Products` بتشتغل عادي مفيش مشكلة، المهم أسماء الميثودات.
- `FrontendSettings.BaseUrl` موجودة من شغل الإيميل (بتتحط في لينك الرسالة).
- الـ Order notifier مش متضاف على Checkout (عشان ميكسرش Handler Tests).
- أي Fake/Mock لـ `IEmailService` لازم يضيف الميثودين الجداد.

## 8) حدود معروفة (مهم)
- **رقم التليفون مش متحقق منه (no OTP)**: ممكن حد يحط رقم غيره. الحل: OTP verification (مرحلة جاية).
- الـ queue في الذاكرة: لو السيرفر عمل restart الـ jobs اللي مخلصتش بتضيع. للـ production: Outbox أو Hangfire.
- WhatsApp: الـ Sandbox يحتاج الرقم يعمل join، والـ production يحتاج Templates معتمدة من Meta.
- الصور على disk محلي: في Docker اعمل volume، ومع أكتر من سيرفر استخدم Blob/S3 (بنفس الـ IFileStorage).
- الأرقام في الـ logs بتتعمل mask.

## 9) خطوات اختبار
1. شغّل Migration.
2. PUT /api/profile برقم + channel=Sms (Provider=Console) → غيّر حالة أوردر → شوف الرسالة في الـ log.
3. POST change-password → الإيميل يوصل. جرّب باسورد غلط 3 مرات → lockout.
4. POST /api/admin/products/with-images بصورتين + mainImageIndex=1 → افتح الرابط `/uploads/products/...`.
5. ارفع ملف .exe مغيّر امتداده لـ .jpg → لازم يترفض (400).
6. ارفع صورة > 5MB → 400.
7. `dotnet test` لـ OrderTrackingTests.
