# E445: THE LAST ERA

پروژه بازی مستقل E445 با Unity؛ یک بازی سه‌بعدی اول‌شخص علمی‌تخیلی، داستان‌محور و آفلاین با هشت فصل برنامه‌ریزی‌شده و روایت زیرنویس فارسی.

## هدف طراحی
- رایگان، آفلاین و بدون حساب اجباری یا خرید درون‌برنامه‌ای
- انتشار هدف: Windows
- زبان پیش‌فرض: فارسی
- روایت داستان با زیرنویس متنی؛ شخصیت‌ها و باس‌ها دیالوگ صوتی ندارند
- هدف حجم نسخه اولیه: حدود 500 MB با محتوای واقعی و فشرده؛ هنوز خروجی نهایی ساخته نشده است

## سخت‌افزار هدف
هدف طراحی، رایانه‌های قدیمی و ضعیف است:
- RAM: حداقل هدف 2 GB
- CPU: دو هسته‌ای قدیمی در حد Core 2 Duo
- GPU: کارت گرافیک قدیمی با حافظه حدود 256 MB
- تنظیمات پیش‌فرض: 30 FPS، بدون سایه پویا و Anti-Aliasing، نورهای پیکسلی حداقلی، فاصله دید کوتاه و بافت‌های کم‌حجم

**محدودیت مهم گرافیکی:** پروژه فعلی روی Unity 2020.3.48f1 است. طبق جدول رسمی Unity 2020 LTS، نسخه Windows Player به GPU با قابلیت DirectX 10 نیاز دارد؛ DirectX 9 به‌تنهایی کافی نیست. بنابراین سازگاری با کارت‌های صرفاً DX9 هنوز هدف قابل تضمین این شاخه نیست. برای پشتیبانی واقعی از DX9 باید یک شاخه جدا با موتور قدیمی‌تر یا فناوری دیگری ساخته و جداگانه آزمایش شود. [Unity 2020 LTS system requirements](https://docs.unity.cn/2020.3/Documentation/Manual/system-requirements.html)

## لانچر ویندوز
پروژه لانچر مستقل در پوشه `Launcher` قرار دارد. این برنامه پیش از بازی باز می‌شود و کیفیت گرافیک، وضوح تصویر و حالت پنجره/تمام‌صفحه را انتخاب می‌کند؛ سپس فایل اجرایی بازی را با آرگومان‌های اختصاصی اجرا می‌کند. لانچر برای .NET Framework 3.5 تنظیم شده تا روی سیستم‌های قدیمی‌تر قابل ساخت باشد. برای ساخت آن، فایل `Launcher/E445Launcher.csproj` را با Visual Studio یا MSBuild سازگار با .NET Framework 3.5 در حالت Release بسازید. خروجی `E445Launcher.exe` را کنار `E445.exe` قرار دهید یا از دکمه «انتخاب بازی» مسیر فایل بازی را بدهید.

## نسخه موتور
Unity 2020.3.48f1، Built-in Render Pipeline.

## فصل‌های ساخته‌شده در شاخه فعلی
- فصل اول: صدای بیداری — میدان نبرد و باس چندمرحله‌ای.
- فصل دوم: شهر بی‌نام — خیابان متروکه، نگهبان‌ها و بازیابی خاطرات.
- فصل سوم: کتابخانه فراموش‌شدگان — آرشیو کم‌جزئیات و خاطرات قابل جمع‌آوری.
- فصل چهارم: هفت دروازه — فعال‌سازی هفت مُهر به‌ترتیب و پاک‌سازی نگهبان‌ها.
- فصل پنجم: گناه سازندگان — تأسیسات اضطراری، پنج نگهبان و سه پایانه آرشیو برای کشف حقیقت.
- فصل ششم: فرمان آخر — هسته مرکزی، سه قطعه فرمان و چهار واحد اجرایی.
- فصل‌های هفتم و هشتم هنوز در دست توسعه‌اند؛ تا پیش از پیاده‌سازی و تست، کامل محسوب نمی‌شوند.

## باز کردن پروژه
1. Unity Hub و Unity Editor نسخه 2020.3.48f1 را نصب کنید.
2. مخزن را به‌صورت یک پروژه Unity باز کنید.
3. صحنه Assets/Scenes/Boot.unity را در Build Settings بررسی کنید.
4. پلتفرم Windows را انتخاب و Build بگیرید.

## پیشرفت و زرادخانه
- پیروزی بر باس نمونه 250 واحد V-Credits پاداش می‌دهد.
- زرادخانه منوی اصلی امکان خرید حداکثر پنج سطح ارتقای قدرت سلاح را با اعتبار داخل بازی فراهم می‌کند.
- اعتبار و سطح ارتقای سلاح به‌صورت محلی روی رایانه ذخیره می‌شوند؛ سرور یا اتصال اینترنت لازم نیست.

## ساخت خودکار لانچر
در GitHub Actions گردش‌کار `Build E445 Windows Launcher` با اجرای دستی یا تغییر فایل‌های پوشه Launcher شروع می‌شود. پس از موفقیت، فایل `E445Launcher.exe` به‌صورت Artifact قابل دریافت خواهد بود. این گردش‌کار فقط لانچر را می‌سازد و بازی Unity را کامپایل نمی‌کند.

## وضعیت فعلی
این مخزن منبع پروژه در حال توسعه است و هنوز بازی کامل یا فایل اجرایی نهایی نیست. فصل‌های اول تا ششم دارای پیاده‌سازی اولیه مبتنی بر هندسه ساده Unity هستند؛ فصل‌های هفتم و هشتم هنوز ساخته نشده‌اند. هنوز کامپایل کامل در Unity Editor، ساخت خروجی ویندوز و آزمایش FPS روی سخت‌افزار واقعی انجام نشده است. مدل‌ها، مراحل داستانی، باس‌های کامل، ذخیره‌سازی پیشرفت و موسیقی/افکت‌های نهایی همچنان نیازمند توسعه‌اند.

## امضا و انتشار
برای انتشار نهایی باید فایل اجرایی با گواهی Code Signing امضا شود. گواهی خودامضا ممکن است هشدار ناشر ناشناس ایجاد کند. کلید خصوصی یا گواهی امضا نباید داخل مخزن قرار بگیرد.


## Combat prototype update

- Three switchable weapons: energy blade (1), pulse rifle (2), and heavy shotgun (3), each with different range, damage, and fire delay.
- Three Arcadia sentinel enemies pursue and attack the player; each defeated sentinel awards 35 V-Credits.
- The First Guardian remains a two-phase boss and awards 250 V-Credits on defeat.
- Left mouse fires/attacks; right mouse performs a short-range counter attempt. The pulse rifle and shotgun currently use lightweight raycast hitscan logic (no expensive projectile simulation).
- All spoken story content remains Persian on-screen subtitles only; there is no character voice acting.

This is still a source prototype. It has not yet been imported, compiled, or tested in the Unity Editor, and no Windows game executable or signed release has been produced.


### Additional arena systems
- Pulse rifle ammunition: 120 loaded / 360 reserve; shotgun: 24 loaded / 72 reserve. Press R to reload; each weapon has its own reload duration.
- Three green repair cells restore up to 35 health each and are consumed on pickup.
- The First Guardian now uses a phase-scaled energy-wave attack at medium range as well as a close-range strike.
- Controls: 1/2/3 switch weapons, R reloads ranged weapons, left mouse attacks, right mouse attempts a counter, Q dashes, Space jumps, Shift sprints, Esc pauses.


### Blood-to-fuel mechanic
- E445 converts the blood essence of defeated Arcadia sentinels into usable energy.
- Each sentinel drops a glowing red blood-essence orb; walk close to absorb it for 35 blood fuel (maximum 100).
- The Q dash consumes 20 blood fuel and performs a stronger burst. If the tank is empty, the dash is unavailable until more blood essence is collected.
- Press F to spend 35 blood fuel on an 8-second Blood Overdrive: movement speed increases by 35% and weapon damage by 75%.
- Blood fuel is capped at 100; the HUD shows the reserve and active overdrive countdown.


### Offline campaign save data

- A lightweight PlayerPrefs save system now tracks total Arcadia sentinels defeated, blood fuel collected, boss victories, and player defeats.
- Defeating the First Guardian unlocks campaign chapter 2 in the local save data.
- All statistics and unlocks remain on the player's computer; no account, network connection, or server is required.
- This is persistence infrastructure only: chapter 2 is marked unlocked, but its playable level and story content have not yet been implemented.


### Chapter 2 prototype: The Nameless City

- Added a chapter-selection screen. Chapter 2 becomes selectable after defeating the First Guardian in Chapter 1.
- Chapter 2 now has its own low-poly abandoned-city street, building blocks, directional lighting, four pursuing wardens, and three collectible memory fragments.
- The player must recover all three memories and reach the memory gate at the end of the road.
- Completing the chapter grants 150 V-Credits and unlocks Chapter 3 in save data.
- The chapter uses the same first-person movement, weapons, blood-fuel pickups, overdrive, and parry mechanics.
