# Telegram orqali vaqtinchalik kirish

Identity API `Telegram:BotUsername` va `Telegram:BotToken` sozlamalarini ishlatadi. Tokenni repositoryga yozmang. Development muhitida Identity API projectining user-secrets sozlamasiga qo'shing:

```powershell
dotnet user-secrets set "Telegram:BotToken" "BOTFATHER_TOKEN" --project .\Gulafshan.Identity.API\Gulafshan.Identity.API.csproj
```

Production'da `Telegram__BotToken` va zarur bo'lsa `Telegram__BotUsername` environment o'zgaruvchilarini maxfiy sozlama sifatida bering. API qayta ishga tushirilishi kerak.

Bot Telegram `getUpdates` orqali ishlaydi: shu token uchun boshqa polling jarayoni yoki faol webhook bo'lmasligi kerak. Sessiyalar vaqtincha Identity jarayoni xotirasida saqlanadi; server qayta ishga tushsa ular bekor bo'ladi. Bir vaqtning o'zida faqat bitta Identity nusxasi ishlatilsin. Ko'p nusxali deployment uchun umumiy saqlash va yagona bot worker kerak.

Foydalanuvchi raqamni saytga kiritib, botni ochadi va o'z Telegram kontaktini yuboradi. Raqam saytda kiritilgan raqam bilan mos kelishi kerak. Bu Telegram hisobidagi kontaktni tasdiqlaydi; alohida SMS orqali SIM egasini tekshirmaydi. Keyinchalik SMS orqali alohida telefon tasdiqlash oqimini joriy qilish mumkin.
