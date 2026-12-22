# ClinicDemo.Api - الكود اللي اتضاف، وليه

آخر تحديث: 2026-12-22

الملف ده بيشرح كل ملف اتضاف أو اتعدل في الـ backend والسبب ورا كل قرار، عشان تقدر تدافع عن كل سطر في الـ interview.
مهم: الكود القديم مالمستهوش - مفيش refactor، مفيش إعادة تسمية، مفيش تغيير في الـ SQL schema، ومفيش migrations. الـ schema فضلت Database First زي ما هي، وكل اللي اتضاف بيستخدم الـ models والـ `ClinicContext` الموجودين.

---

## 1) ملخص الملفات

| الملف | الحالة | الغرض |
|---|---|---|
| `ClinicDemo.Api/DTOs/RegisterRequest.cs` | جديد | شكل الـ body اللي بييجي لـ `POST /api/auth/register` |
| `ClinicDemo.Api/DTOs/UpdatePrescriptionRequest.cs` | جديد | شكل الـ body اللي بييجي لـ `PUT /api/prescriptions/{id}` |
| `ClinicDemo.Api/Controllers/HealthController.cs` | جديد | `GET /api/health` - حالة الـ API والـ database |
| `ClinicDemo.Api/Middleware/ExceptionHandlingMiddleware.cs` | جديد | أي exception مش متعامل معاه يرجّع JSON بشكل واحد |
| `ClinicDemo.Api/Controllers/AuthController.cs` | متعدل | اتضاف `register` و `me`، والـ login زي ما هو |
| `ClinicDemo.Api/Controllers/PrescriptionsController.cs` | متعدل | اتضاف `GET {id}` و `PUT {id}` و `DELETE {id}`، والـ print زي ما هو |
| `ClinicDemo.Api/Program.cs` | متعدل | تسجيل الـ exception middleware (سطرين بس) |

---

## 2) الـ endpoints بعد الإضافة

| Method | Route | Auth | بيرجع إيه |
|---|---|---|---|
| POST | `/api/auth/login` | Anonymous | `{ token, fullName }` |
| POST | `/api/auth/register` | Anonymous | `{ token, fullName }` |
| GET | `/api/auth/me` | JWT | `{ id, username, fullName }` |
| GET | `/api/patients` | JWT | كل مرضى الدكتور صاحب الـ token |
| POST | `/api/patients` | JWT | المريض اللي اتضاف |
| GET | `/api/patients/{id}` | JWT | المريض + كل الـ prescriptions بتاعته |
| PUT | `/api/patients/{id}` | JWT | `204 No Content` |
| DELETE | `/api/patients/{id}` | JWT | `204 No Content` |
| POST | `/api/prescriptions` | JWT | الروشتة اللي اتضافت |
| GET | `/api/prescriptions/patient/{patientId}` | JWT | كل روشتات مريض واحد |
| GET | `/api/prescriptions/{id}` | JWT | روشتة واحدة |
| PUT | `/api/prescriptions/{id}` | JWT | `204 No Content` |
| DELETE | `/api/prescriptions/{id}` | JWT | `204 No Content` |
| GET | `/api/prescriptions/{id}/print` | JWT | صفحة HTML جاهزة للطباعة (RTL) |
| GET | `/api/health` | Anonymous | `{ status, database, serverTimeUtc }` |

---

## 3) الملفات الجديدة - ملف ملف

### `DTOs/RegisterRequest.cs`
فيه `Username` و `Password` و `FullName` بس.
السبب: الـ `Doctor` model عنده 4 أعمدة (`Id`, `Username`, `PasswordHash`, `FullName`) ومفيش `Email` ولا `Phone`، فمش منطقي أعمل DTO بحقول مش موجودة في الـ database. لو حبيت تضيف email بعدين، ده تغيير في الـ schema وبالتالي migration، وده مش من ضمن الشغل هنا.
الفايدة العملية: الـ client مش هيقدر يبعت `PasswordHash` ولا `Id` ولا `DoctorId` - هو بيبعت الحقول اللي مسموح له بيها بس.

### `DTOs/UpdatePrescriptionRequest.cs`
فيه `Medication` و `Dose` و `Notes` - بدون `PatientId`.
السبب: الـ update مالوش دعوة ينقل روشتة من مريض لمريض. لو خلينا `PatientId` جوه الـ update، ده يفتح باب إن حد يبعت `PatientId` بتاع مريض مش بتاعه، ولازم أتحقق منه من جديد. الأبسط والأأمن إن الروشتة تفضل على مريضها، وأي تحويل يبقى delete + create.

### `Controllers/HealthController.cs`
`GET /api/health` بيرجع `status` و `database` و `serverTimeUtc`.
`database` بيتحدد بـ `_db.Database.CanConnectAsync()` - يعني بيتأكد إن الـ connection string شغال والـ SQL Server رادّ، مش مجرد إن الـ process عايش.
لو الـ database واقعة بيرجع `503` مع نفس الشكل، مش `500`.
السبب في وجوده: أي API بيتسلّم لمكان محترم لازم يكون عنده health endpoint، عشان الـ load balancer أو الـ monitoring يعرف يفصل instance عن الخدمة من غير ما يفتح Swagger. ودي كمان حجة إنك فاهم إن الـ API مش بس controllers.
`[AllowAnonymous]` لأن الـ monitoring بيرن عليه من غير token.

### `Middleware/ExceptionHandlingMiddleware.cs`
أي exception مش متعامل معاه بيتحول لرد JSON واحد:

```json
{ "status": 500, "message": "...", "traceId": "0HN..." }
```

القرارات جواه:
- **`try/catch` حوالين `_next(context)`** - يعني بيشوف كل request بيعدي، من أول الـ pipeline لآخره.
- **`_logger.LogError`** - الـ exception بتتسجل كاملة (بـ stack trace) في الـ logs، لكن الـ client مش بياخد الـ stack trace. السبب: تسريب تفاصيل داخلية للـ client ثغرة أمنية، ومحدش محتاجها.
- **`if (context.Response.HasStarted) throw;`** - لو الرد ابتدى فعلاً اتبعت (مثلاً الـ exception حصل بعد ما اتكتب جزء من الـ body)، مش ممكن أغيّر الـ status code ولا الـ headers؛ في الحالة دي أعيد رمي الـ exception بدل ما أحاول أعمل رد نصه بايظ.
- **`message` بيتغير حسب البيئة**: في Development بيرجع `ex.Message` عشان تعرف السبب بسرعة وانت بتشتغل، وفي Production بيرجع رسالة عامة. التفصيل الحقيقي موجود في الـ logs عن طريق `traceId`.
- **`traceId`** - ده `HttpContext.TraceIdentifier`، وهو نفس اللي بيظهر في الـ logs، فتقدر تربط شكوى المستخدم بالسطر اللي في الـ log.
- **`JsonSerializer.Serialize`** بدل ما أعمل object وأرجعه: احنا جوه middleware مش جوه controller، فمفيش `Ok()` هنا؛ بنكتب على الـ `Response` مباشرة.
- **مكانه في الـ pipeline** (`Program.cs` بعد `builder.Build()` وقبل أي middleware تاني): عشان يلف كل حاجة بعده. لو حطيته بعد `UseAuthentication` مثلاً، أي exception في الـ authentication نفسه مش هيمسكه.

### ليه middleware ومش `try/catch` في كل action؟
لأن الـ DRY: شكل واحد للخطأ في كل الـ API، ومكان واحد يتعدل. ودي كمان الطريقة اللي أي team بيعملها في production، فبتفرق في الـ interview.

---

## 4) الملفات المعدّلة - إيه اللي اتضاف بالظبط

### `Controllers/AuthController.cs`

**`POST /api/auth/register`** (جديد)
- بيتحقق من `Username` و `Password` و `FullName` إنهم مش فاضيين، والـ password 6 حروف على الأقل. 6 هو حد بسيط ومفهوم، ومش بيفرض policy معقدة على الـ hiring test.
- بيتأكد إن الـ username مش مأخوذ قبل الإضافة، وبيرجع `409 Conflict` مع `{ message }`. السبب: `UQ_Doctors_Username` unique index موجود في الـ database، فلو سيبتها للـ database هترجع `DbUpdateException` وده هيبقى `500` - الـ `409` أوضح للـ client.
- الـ password بيتخزن `BCrypt.HashPassword(...)` - نفس الطريقة اللي الـ seed بيستخدمها، فالـ login شغال معاه من غير أي تغيير.
- بيرجع `{ token, fullName }` بنفس شكل الـ login، عشان الـ front-end يقدر يدخل على طول بعد التسجيل من غير request زيادة. وبيستخدم نفس `CreateToken` الموجود، فمفيش تكرار لمنطق الـ JWT.

**`GET /api/auth/me`** (جديد)
- `[Authorize]` - لازم token.
- بياخد الـ id من الـ claim `ClaimTypes.NameIdentifier` (نفس اللي `CreateToken` بتحطه)، وبيرجع `{ id, username, fullName }` من الـ database.
- ليه من الـ database ومش من الـ claims؟ عشان لو الدكتور اتمسح أو الاسم اتغير، الـ endpoint يقول الحقيقة الحالية. والـ claim بيفضل صح للـ authorization بس.
- لو الدكتور مش موجود بيرجع `404` بدل ما يرجّع بيانات من الـ token.

**الـ login**: زي ما هو بالحرف. بس ضفت `[AllowAnonymous]` عليه صريحة - مش تغيير سلوك، بس توضيح إنه مفتوح، لأن `me` بقى `[Authorize]` في نفس الـ controller.

### `Controllers/PrescriptionsController.cs`

**`GET /api/prescriptions/{id}`** (جديد)
- بيرجع روشتة واحدة + `PatientId` بتاعها.
- الفلتر: `p.Id == id && p.Patient.DoctorId == doctorId` - يعني الروشتة بتاعة دكتور تاني بترجع `404` مش `403`. السبب: مينفعش أقول لحد إن الـ id ده موجود أصلاً؛ `404` بيمنع الـ enumeration.

**`PUT /api/prescriptions/{id}`** (جديد)
- بيعدل `Medication` و `Dose` و `Notes` بس.
- نفس فلتر الملكية قبل أي تعديل، و`Medication` إجباري (نفس قاعدة الـ create).
- بيرجع `204 No Content` - نفس أسلوب `PUT /api/patients/{id}` الموجود عندك، فالـ front-end يتعامل مع الاتنين بنفس الطريقة.

**`DELETE /api/prescriptions/{id}`** (جديد)
- فلتر الملكية، بعدين `Remove` + `SaveChanges`، و`204`.
- ملاحظة على الـ schema: `FK_Prescriptions_Patients` معمول `ON DELETE CASCADE` في `01_schema.sql`، يعني مسح المريض بيمسح روشتاته على مستوى الـ database، من غير أي كود زيادة. الـ DELETE بتاع الروشتة لوحدها لسه له لزوم لما تحب تمسح روشتة واحدة وتسيب المريض.

**`GET /api/prescriptions/{id}/print`**: زي ما هو بالحرف، مالمستهوش.

**ملاحظة على الـ routing**: `GET {id:int}` و `GET patient/{patientId:int}` مش بيتعارضوا لأن `patient` مش `int`، فالـ route matching بيفرّق بينهم.

### `Program.cs`
سطرين بس:

```csharp
using ClinicDemo.Api.Middleware;
...
app.UseMiddleware<ExceptionHandlingMiddleware>();
```

بعد `builder.Build()` وقبل الـ Swagger و الـ authentication، عشان يمسك أي exception في أي middleware بعده. باقي الملف زي ما هو - حتى التكرار اللي في `app.UseAuthorization()` مرتين سيبته، مش شغلي أعمل cleanup من غير ما تطلب.

---

## 5) القرارات المهمة وليه

### DoctorId من الـ JWT ومش من الـ client
- الـ `DoctorId` بيتقرأ من `User.FindFirstValue(ClaimTypes.NameIdentifier)` - يعني من الـ token اللي الـ server نفسه وقّعه، ومحدش يقدر يزوّرها من غير الـ signing key.
- لو جاي من الـ body أو من الـ query، أي حد بيعمل login بحساب دكتور يقدر يبعت `doctorId` بتاع دكتور تاني ويشوف مرضاه. ده اسمه **IDOR** (Insecure Direct Object Reference) وهو أشهر bug في تطبيقات الـ CRUD.
- كل read وكل write مفلتر بالـ `DoctorId` ده: `GetAll`, `GetById`, `Update`, `Delete` في المرضى، و`Create`, `GetForPatient`, `GetById`, `Update`, `Delete`, `Print` في الروشتات. يعني دكتور تاني بيشوف `404` على أي حاجة مش بتاعته.

### الـ print بيرجع HTML ومش PDF library
- الـ endpoint بيرجع `Content(html, "text/html; charset=utf-8")` - صفحة RTL جاهزة، والمتصفح هو اللي يطبعها (Ctrl+P) أو يحولها PDF من نفسه.
- ليه: أي PDF library في .NET (iText, QuestPDF, Syncfusion) بتضيف package، وترخيص (iText AGPL)، ومشكلة في العربي والـ RTL - محتاجة font مضمّن وإلا الحروف تطلع مربعات. الـ HTML بيطبع عربي صح من غير أي package، والـ CSS اللي جوه الصفحة هو اللي بيظبط الشكل.
- وكمان: الـ front-end يقدر يعرضها في iframe أو يفتحها في tab جديد من غير ما يعمل parse لملف.

### BCrypt ومش SHA256
- `BCrypt.Verify` / `HashPassword` - الـ hash بيحتوي على الـ salt جواه، فمفيش حاجة تتخزن جنبه.
- BCrypt مقصود إنه بطيء (work factor)، فمحاولات الـ brute force تبقى مكلفة. SHA256 سريع جداً، وده بالظبط اللي بيخليه غلط للـ passwords: أي حد عنده الـ database يقدر يجرب مليارات في الثانية، و rainbow tables جاهزة.
- الكود القديم كان مستخدم BCrypt أصلاً، فماغيرتوش - أي طريقة تانية كانت هتكسر الـ seed والـ login الموجودين.

### ليه DTOs ومش الـ entity مباشرة
- لو الـ action خدت `Patient` entity، الـ model binder كان هيقبل `DoctorId` و `Id` من الـ body، وده بالظبط اللي بنمنعه فوق.
- كمان الـ DTO بيمنع over-posting: الـ client بيبعت الحقول اللي مسموح له بيها بس.
- الـ DTOs الموجودة (`CreatePatientRequest`, `UpdatePatientRequest`, `CreatePrescriptionRequest`) سبتها زي ما هي، وضفت اللي كان ناقص بس.

---

## 6) حاجات لازم تكون عارفها

1. **مفيش migrations ومفيش تغيير في الـ schema.** كل حاجة مبنية على الجداول الموجودة. الحاجة الوحيدة اللي محتاجة `Doctor` row موجودة هي الـ register، وهو بيعمل insert في نفس الجدول.
2. **مفيش build ولا run اتعمل هنا** - الكود اتكتب واتراجع بالعين، ومحتاج `dotnet build` عندك الأول.
3. **الـ seed** في `Program.cs` لسه بيعمل `dr.ahmed` / `Passw0rd!` لو مفيش دكاترة. سيبته زي ما هو.
4. **`GET /api/health` بيرن على الـ database**، فلو الـ SQL Server مقفول بيرجع `503` وده مقصود.
5. **الـ `message` في الـ 500** بيتغير حسب البيئة: تفصيل الـ exception في Development، ورسالة عامة في Production.
6. **الـ prescriptions بتتمسح مع المريض** تلقائياً لأن `FK_Prescriptions_Patients` معمول `ON DELETE CASCADE` في السكربت - ده سلوك الـ schema، والكود مش بيضيف حاجة.

---

## 7) طريقة سريعة للتجربة

```http
POST http://localhost:5073/api/auth/login
Content-Type: application/json

{ "username": "dr.ahmed", "password": "Passw0rd!" }
```

خد الـ `token` وحطه في Swagger (زرار Authorize، الـ token لوحده من غير كلمة Bearer)، وبعدها:

```http
GET http://localhost:5073/api/health
GET http://localhost:5073/api/auth/me
POST http://localhost:5073/api/auth/register
Content-Type: application/json

{ "username": "dr.sara", "password": "Passw0rd!", "fullName": "د. سارة" }
```

للتأكد إن الـ isolation شغال: اعمل login بدكتور تاني وجرب تفتح `/api/patients/{id}` بتاع مريض الدكتور الأول - لازم ترجع `404`.

---

## 8) نسخة شغالة على الإنترنت للتجربة

الـ API مرفوع وشغال على استضافة MonsterASP (نفس الحساب، Free plan) عشان تقدر تجرب الـ flow من المتصفح أو Postman من غير ما تشغل SQL Server على جهازك:

- الرابط: https://clinicdemo.tryasp.net (شهادة Let's Encrypt، والـ http بيحوّل تلقائي على https بفضل `UseHttpsRedirection`)
- Swagger: مش شغال على النسخة المرفوعة لأن `Program.cs` بيفعّله في Development بس، والسيرفر شغال Production. لو عايزه للتجربة، ضيف environment variable اسمها `ASPNETCORE_ENVIRONMENT` بقيمة `Development` من Scripting > Environment variables واعمل restart.
- Health: https://clinicdemo.tryasp.net/api/health
- Database: SQL Server على نفس الاستضافة، اسم الـ database `db89891` (نفس سكربت `01_schema.sql` بدون سطرَي `CREATE DATABASE` / `USE` لأنه موجود بالفعل، وبدون الـ seed اللي فيه `REPLACE_WITH_HASH` - الـ API بيعمل seed للدكتور `dr.ahmed` بكلمة `Passw0rd!` بنفسه أول مرة يقوم).

الـ connection string ومفتاح الـ JWT مش في `appsettings.json` على السيرفر: اتحطوا كـ environment variables في لوحة الاستضافة (`ConnectionStrings__DefaultConnection` و `Jwt__Key`)، عشان الـ secrets متبقاش في الـ repo. القيم نفسها موجودة في لوحة التحكم بتاعت الموقع، مش هنا.

---

## 9) CORS و Swagger (اتضافوا بعد المراجعة)

### CORS باسم `AngularDev`
```csharp
builder.Services.AddCors(o => o.AddPolicy("AngularDev", p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));
...
app.UseCors("AngularDev");
```
- الـ Angular dev server بيشتغل على `http://localhost:4200`، والمتصفح بيمنع أي request من origin مختلف إلا لو السيرفر قال إنه مسموح. من غير الـ policy دي، أول ما الـ front-end ينده على الـ API هتلاقي CORS error في الـ console وكل حاجة تفشل.
- **ليه named policy ومش `AllowAnyOrigin`**: لو سمحت أي origin، أي موقع يقدر ينده على الـ API من متصفح المستخدم. لما الـ front-end يترفع على دومين حقيقي، تعديل واحد بس في السطر ده يضيف الـ origin الجديد. السياسة مفتوحة في الـ headers والـ methods لأن الـ Angular بيبعت `Content-Type: application/json` و `Authorization`، ولازم يعدي `PUT` و `DELETE` كمان.
- **`app.UseCors` قبل `UseAuthentication`**: الـ CORS لازم يرد على الـ preflight (`OPTIONS`) قبل أي حاجة تتحقق من الـ token، وإلا الـ preflight نفسه يرجع `401` والمتصفح يمنع الـ request الحقيقي. الـ `OPTIONS` مش بياخد token، فترتيبه قبل الـ authentication ضروري.

### Swagger: `AddSecurityRequirement`
- الـ `AddSecurityDefinition` لوحدها بتعرّف الـ scheme بس، يعني زرار Authorize بيظهر لكن الـ token مش بيتربط بأي operation، وكل call من Swagger بيرجع `401`.
- الإضافة بتربط الـ scheme بكل الـ operations:
```csharp
c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
{
    { new OpenApiSecuritySchemeReference("Bearer", doc), new List<string>() }
});
```
- لاحظ إن `AddSecurityRequirement` في Swashbuckle 10 بياخد `Func<OpenApiDocument, OpenApiSecurityRequirement>` مش الـ object نفسه، والـ `OpenApiSecuritySchemeReference` بياخد الـ document عشان يحل الـ reference. لو كتبتها بالطريقة القديمة (dictionary بـ `Reference`) الكود مش هيكومبايل على النسخة دي.
- اتأكدت إن Swagger UI بيبعت الـ header فعلاً: authorize بـ token من `/api/auth/login` وبعدها `GET /api/auth/me` رجع `200` من داخل Swagger.
- Swagger لسه Development-only زي ما كان في `Program.cs`، فالنسخة اللي على Production مش بتعرضه.
