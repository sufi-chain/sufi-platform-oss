using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class EdgeSetup
{
    public static bool IsSetupPath(PathString path) =>
        path.Equals("/setup", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-run-ca.crt", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/sufi-run-ca.mobileconfig", StringComparison.OrdinalIgnoreCase);

    public static async Task WriteAsync(
        HttpContext context,
        LocalCertificateAuthority authority,
        EdgeRouteTable table,
        int httpsPort,
        int httpPort)
    {
        if (context.Request.Path.Equals("/sufi-run-ca.crt", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "application/x-x509-ca-cert";
            context.Response.Headers.ContentDisposition = "attachment; filename=\"sufi-run-ca.crt\"";
            await context.Response.Body.WriteAsync(authority.ExportPublicRoot());
            return;
        }

        if (context.Request.Path.Equals("/sufi-run-ca.mobileconfig", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "application/x-apple-aspen-config";
            context.Response.Headers.ContentDisposition = "attachment; filename=\"sufi-run-ca.mobileconfig\"";
            await context.Response.WriteAsync(MobileConfig(authority));
            return;
        }

        var language = PickLanguage(context.Request);
        var host = EdgeRouteTable.NormalizeHost(context.Request.Query["host"])
            ?? table.Snapshot.Keys.FirstOrDefault()
            ?? "sufi.local";
        var testUrl = EdgeListenPorts.PublicHttpsUrl(host, httpsPort);
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(Page(language, authority, host, testUrl, httpPort));
    }

    public static string MobileConfig(LocalCertificateAuthority authority)
    {
        var payload = Convert.ToBase64String(authority.ExportPublicRoot());
        var rootId = StableGuid(authority.Sha256Fingerprint + ":root");
        var profileId = StableGuid(authority.Sha256Fingerprint + ":profile");
        var document = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(
                "plist",
                new XAttribute("version", "1.0"),
                new XElement(
                    "dict",
                    new XElement("key", "PayloadContent"),
                    new XElement(
                        "array",
                        new XElement(
                            "dict",
                            new XElement("key", "PayloadCertificateFileName"),
                            new XElement("string", "sufi-run-ca.cer"),
                            new XElement("key", "PayloadContent"),
                            new XElement("data", payload),
                            new XElement("key", "PayloadDescription"),
                            new XElement("string", "Sufi Run local certificate"),
                            new XElement("key", "PayloadDisplayName"),
                            new XElement("string", "Sufi Run Local CA"),
                            new XElement("key", "PayloadIdentifier"),
                            new XElement("string", "run.sufi.local-ca"),
                            new XElement("key", "PayloadType"),
                            new XElement("string", "com.apple.security.root"),
                            new XElement("key", "PayloadUUID"),
                            new XElement("string", rootId),
                            new XElement("key", "PayloadVersion"),
                            new XElement("integer", "1"))),
                    new XElement("key", "PayloadDisplayName"),
                    new XElement("string", "Sufi Run Local CA"),
                    new XElement("key", "PayloadIdentifier"),
                    new XElement("string", "run.sufi.local-ca.profile"),
                    new XElement("key", "PayloadRemovalDisallowed"),
                    new XElement("false"),
                    new XElement("key", "PayloadType"),
                    new XElement("string", "Configuration"),
                    new XElement("key", "PayloadUUID"),
                    new XElement("string", profileId),
                    new XElement("key", "PayloadVersion"),
                    new XElement("integer", "1"))));
        return document.ToString();
    }

    public static string PickLanguage(HttpRequest request)
    {
        var requested = request.Query["lang"].ToString();
        if (Texts.ContainsKey(requested))
        {
            return requested;
        }

        var header = request.Headers.AcceptLanguage.ToString();
        foreach (var part in header.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var tag = part.Split(';')[0].Trim();
            if (Texts.ContainsKey(tag))
            {
                return tag;
            }

            var prefix = tag.Split('-')[0];
            var match = Texts.Keys.FirstOrDefault(key => key.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || key.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return "en";
    }

    private static string Page(
        string language,
        LocalCertificateAuthority authority,
        string host,
        string testUrl,
        int httpPort)
    {
        var text = Texts[language];
        var rtl = language is "ar" or "fa" or "he" ? "rtl" : "ltr";
        var download = language is "en" ? "/sufi-run-ca.crt" : $"/sufi-run-ca.crt?lang={language}";
        var profile = "/sufi-run-ca.mobileconfig";
        var setup = httpPort == 80 ? "/setup" : $"/setup";
        return $$"""
            <!DOCTYPE html>
            <html lang="{{language}}" dir="{{rtl}}">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1" />
              <title>{{WebUtility.HtmlEncode(text.Title)}}</title>
              <style>
                body { font: 16px/1.45 system-ui, sans-serif; margin: 0; background: #f4f1ea; color: #1d1a16; }
                main { max-width: 42rem; margin: 0 auto; padding: 1.25rem; }
                h1 { font-size: 1.4rem; }
                .card { background: #fff; border-radius: 12px; padding: 1rem; margin: 0.75rem 0; }
                .fp { font-family: ui-monospace, Consolas, monospace; word-break: break-all; font-size: 0.85rem; }
                a.button, button { display: inline-block; background: #1f4d3a; color: #fff; text-decoration: none; border: 0; border-radius: 8px; padding: 0.55rem 0.9rem; margin: 0.25rem 0.25rem 0.25rem 0; }
                nav a { margin-inline-end: 0.75rem; }
                ol { padding-inline-start: 1.2rem; }
              </style>
            </head>
            <body>
              <main>
                <h1>{{WebUtility.HtmlEncode(text.Title)}}</h1>
                <div class="card">
                  <p>{{WebUtility.HtmlEncode(text.Intro)}}</p>
                  <p>{{WebUtility.HtmlEncode(text.Compare)}}</p>
                  <p class="fp">SHA-256 {{authority.Sha256Fingerprint}}</p>
                  <p class="fp">SHA-1 {{authority.Sha1Thumbprint}}</p>
                </div>
                <nav class="card">
                  <a href="{{setup}}?host={{Uri.EscapeDataString(host)}}&amp;lang={{language}}&amp;device=iphone">iPhone</a>
                  <a href="{{setup}}?host={{Uri.EscapeDataString(host)}}&amp;lang={{language}}&amp;device=android">Android</a>
                  <a href="{{setup}}?host={{Uri.EscapeDataString(host)}}&amp;lang={{language}}&amp;device=windows">Windows</a>
                </nav>
                <div class="card">
                  <p>
                    <a class="button" href="{{profile}}">{{WebUtility.HtmlEncode(text.DownloadProfile)}}</a>
                    <a class="button" href="{{download}}">{{WebUtility.HtmlEncode(text.DownloadCert)}}</a>
                    <a class="button" href="{{WebUtility.HtmlEncode(testUrl)}}">{{WebUtility.HtmlEncode(text.Test)}}</a>
                  </p>
                  <h2>iPhone / iPad</h2>
                  <ol>{{Items(text.Iphone)}}</ol>
                  <h2>Android</h2>
                  <ol>{{Items(text.Android)}}</ol>
                  <h2>Windows</h2>
                  <ol>{{Items(text.Windows)}}</ol>
                </div>
                <div class="card">
                  <h2>{{WebUtility.HtmlEncode(text.InstallTitle)}}</h2>
                  <p>{{WebUtility.HtmlEncode(text.InstallIntro)}}</p>
                  <ol>{{Items(text.Install)}}</ol>
                  <p>{{WebUtility.HtmlEncode(text.Limits)}}</p>
                </div>
                <div class="card">
                  <h2>{{WebUtility.HtmlEncode(text.HelpTitle)}}</h2>
                  <p>{{WebUtility.HtmlEncode(text.Help)}}</p>
                  <p>{{WebUtility.HtmlEncode(text.Remove)}}</p>
                </div>
              </main>
              <script>
                const device = new URLSearchParams(location.search).get("device")
                  || (/iPhone|iPad|iPod/i.test(navigator.userAgent) ? "iphone"
                    : /Android/i.test(navigator.userAgent) ? "android" : "windows");
                const heading = [...document.querySelectorAll("h2")].find((node) =>
                  device === "iphone" ? node.textContent.includes("iPhone")
                    : device === "android" ? node.textContent.includes("Android")
                    : node.textContent.includes("Windows"));
                heading?.scrollIntoView();
              </script>
            </body>
            </html>
            """;
    }

    private static string Items(IEnumerable<string> steps) =>
        string.Join("", steps.Select(step => $"<li>{WebUtility.HtmlEncode(step)}</li>"));

    private static string StableGuid(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return new Guid(hash.AsSpan(0, 16)).ToString();
    }

    private sealed record Guide(
        string Title,
        string Intro,
        string Compare,
        string DownloadProfile,
        string DownloadCert,
        string Test,
        string[] Iphone,
        string[] Android,
        string[] Windows,
        string InstallTitle,
        string InstallIntro,
        string[] Install,
        string Limits,
        string HelpTitle,
        string Help,
        string Remove);

    private static readonly Dictionary<string, Guide> Texts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = En(),
        ["fa"] = En() with
        {
            Title = "راه‌اندازی دستگاه",
            Intro = "این دستگاه را به همان وای‌فای رایانهٔ سرور وصل کنید. وای‌فای مهمان اغلب این کار را مسدود می‌کند. این کار برای هر دستگاه و هر رایانهٔ سرور یک بار انجام می‌شود.",
            Compare = "فقط اگر این سرور مال شما یا محل کارتان است ادامه دهید. اثر انگشت گواهی را با برنامهٔ Sufi Run مقایسه کنید، نه با این صفحه.",
            DownloadProfile = "دریافت نمایه",
            DownloadCert = "دریافت گواهی",
            Test = "آزمایش اتصال",
            Iphone =
            [
                "کد QR را با برنامهٔ دوربین اسکن کنید و پیوند را در سافاری باز کنید.",
                "دریافت نمایه را بزنید، سپس اجازه دهید.",
                "تنظیمات را باز کنید و Profile Downloaded را بزنید. اگر نبود، به General > VPN & Device Management بروید.",
                "Install را بزنید، رمز را وارد کنید و تأیید کنید.",
                "به General > About > Certificate Trust Settings بروید و گواهی Sufi Run را روشن کنید.",
                "به سافاری برگردید و آزمایش اتصال را بزنید.",
            ],
            Android =
            [
                "کد QR را با دوربین اسکن کنید و پیوند را در کروم باز کنید.",
                "دریافت گواهی را بزنید. باز کردن فایل دریافت‌شده در اندرویدهای جدید آن را نصب نمی‌کند.",
                "تنظیمات را باز کنید، CA certificate را جستجو کنید و آن را انتخاب کنید. نام منوها در هر برند فرق دارد.",
                "Install anyway را بزنید، قفل صفحه را تأیید کنید و فایل دریافت‌شده را انتخاب کنید.",
                "به کروم برگردید و آزمایش اتصال را بزنید. اندروید ممکن است بگوید شبکه قابل پایش است؛ این پیام برای هر گواهی اضافه‌شده عادی است.",
            ],
            Windows =
            [
                "نشانی راه‌اندازی زیر کد QR را در Edge یا کروم بنویسید.",
                "دریافت گواهی را انتخاب کنید و فایل را باز کنید.",
                "Install Certificate > Current User > Next را انتخاب کنید.",
                "Place all certificates in the following store > Browse > Trusted Root Certification Authorities را انتخاب کنید.",
                "Next > Finish را انتخاب کنید. اثر انگشت را با برنامه مقایسه کنید، سپس Yes را بزنید.",
                "مرورگر را دوباره باز کنید، نشانی راه‌اندازی را دوباره باز کنید و آزمایش اتصال را بزنید.",
            ],
            InstallTitle = "نصب برنامه",
            InstallIntro = "پس از موفقیت آزمایش اتصال، نشانی HTTPS را باز کنید. صفحهٔ HTTP راه‌اندازی نصب نمی‌شود.",
            Install =
            [
                "آیفون و آیپد: در سافاری Share > Add to Home Screen > Add را بزنید. از نماد جدید باز کنید و دوباره وارد شوید.",
                "اندروید: در کروم منو را باز کنید و Install app یا Add to Home screen را بزنید.",
                "ویندوز: در Edge مسیر Apps > Install this site as an app را باز کنید. در کروم از نماد نصب در نوار نشانی استفاده کنید.",
            ],
            Limits = "برنامه به روشن و در دسترس بودن رایانهٔ سرور نیاز دارد. بدون اتصال کار نمی‌کند. هر سرور یک برنامهٔ جدا است. تغییر نام، درگاه یا حالت دسترسی یعنی نصب دوباره.",
            HelpTitle = "اگر کار نکرد",
            Help = "وای‌فای، VPN یا DNS خصوصی، مرحلهٔ اعتماد همان دستگاه، و روشن بودن رایانه و سرور را بررسی کنید.",
            Remove = "برای برداشتن دسترسی، گواهی Sufi Run را از آن دستگاه حذف کنید. در آیفون Certificate Trust Settings را هم خاموش کنید. در ویندوز آن را از Trusted Root Certification Authorities حذف کنید.",
        },
        ["ar"] = En() with
        {
            Title = "إعداد الجهاز",
            Intro = "صِل هذا الجهاز بنفس شبكة الواي فاي الخاصة بحاسوب الخادم. شبكة الضيوف غالباً تمنع ذلك. يتم ذلك مرة واحدة لكل جهاز ولكل حاسوب خادم.",
            Compare = "تابع فقط إذا كان هذا خادمك أو خادم مكان عملك. قارن بصمة الشهادة مع تطبيق Sufi Run وليس مع هذه الصفحة.",
            DownloadProfile = "تنزيل الملف التعريفي",
            DownloadCert = "تنزيل الشهادة",
            Test = "اختبار الاتصال",
            Iphone =
            [
                "امسح رمز QR بتطبيق الكاميرا وافتح الرابط في سفاري.",
                "اضغط تنزيل الملف التعريفي ثم اسمح.",
                "افتح الإعدادات واضغط Profile Downloaded. إن لم يظهر فانتقل إلى General > VPN & Device Management.",
                "اضغط Install وأدخل رمز المرور ثم أكّد.",
                "انتقل إلى General > About > Certificate Trust Settings وشغّل شهادة Sufi Run.",
                "عد إلى سفاري واضغط اختبار الاتصال.",
            ],
            Android =
            [
                "امسح رمز QR بالكاميرا وافتح الرابط في كروم.",
                "اضغط تنزيل الشهادة. فتح الملف الذي تم تنزيله لا يثبّته في إصدارات أندرويد الحديثة.",
                "افتح الإعدادات وابحث عن CA certificate ثم اختره. تختلف أسماء القوائم حسب الشركة.",
                "اضغط Install anyway وأكّد قفل الشاشة ثم اختر الملف الذي تم تنزيله.",
                "عد إلى كروم واضغط اختبار الاتصال. قد يقول أندرويد إن الشبكة يمكن مراقبتها؛ هذا التنبيه طبيعي لأي شهادة مضافة.",
            ],
            Windows =
            [
                "اكتب عنوان الإعداد الظاهر تحت رمز QR في Edge أو كروم.",
                "اختر تنزيل الشهادة وافتح الملف.",
                "اختر Install Certificate > Current User > Next.",
                "اختر Place all certificates in the following store > Browse > Trusted Root Certification Authorities.",
                "اختر Next > Finish. قارن البصمة مع التطبيق ثم اختر Yes.",
                "أعد تشغيل المتصفح وافتح عنوان الإعداد مرة أخرى ثم اختر اختبار الاتصال.",
            ],
            InstallTitle = "تثبيت التطبيق",
            InstallIntro = "بعد نجاح اختبار الاتصال افتح عنوان HTTPS. لا يمكن تثبيت صفحة الإعداد عبر HTTP.",
            Install =
            [
                "آيفون وآيباد: في سفاري اضغط Share > Add to Home Screen > Add. افتحه من الأيقونة الجديدة وسجّل الدخول مرة أخرى.",
                "أندرويد: في كروم افتح القائمة واضغط Install app أو Add to Home screen.",
                "ويندوز: في Edge افتح Apps > Install this site as an app. في كروم استخدم أيقونة التثبيت في شريط العنوان.",
            ],
            Limits = "يحتاج التطبيق إلى أن يكون حاسوب الخادم قيد التشغيل ومتاحاً. لا يعمل دون اتصال. كل خادم تطبيق منفصل. تغيير الاسم أو المنفذ أو وضع الوصول يعني التثبيت مرة أخرى.",
            HelpTitle = "إذا لم يعمل",
            Help = "تحقق من الواي فاي أو VPN أو DNS الخاص، وخطوة الثقة لذلك الجهاز، وما إذا كان الحاسوب والخادم قيد التشغيل.",
            Remove = "لإزالة الوصول احذف شهادة Sufi Run من ذلك الجهاز. على آيفون أوقف أيضاً Certificate Trust Settings. على ويندوز احذفها من Trusted Root Certification Authorities.",
        },
        ["es"] = En() with { Title = "Configurar un dispositivo", DownloadCert = "Descargar certificado", Test = "Probar conexión", InstallTitle = "Instalar la aplicación" },
        ["de"] = En() with { Title = "Gerät einrichten", DownloadCert = "Zertifikat laden", Test = "Verbindung testen", InstallTitle = "App installieren" },
        ["fr"] = En() with { Title = "Configurer un appareil", DownloadCert = "Télécharger le certificat", Test = "Tester la connexion", InstallTitle = "Installer l’application" },
        ["he"] = En() with { Title = "הגדרת מכשיר", DownloadCert = "הורדת אישור", Test = "בדיקת חיבור", InstallTitle = "התקנת היישום" },
        ["it"] = En() with { Title = "Configura un dispositivo", DownloadCert = "Scarica certificato", Test = "Prova connessione", InstallTitle = "Installa l’app" },
        ["ja"] = En() with { Title = "デバイスの設定", DownloadCert = "証明書をダウンロード", Test = "接続をテスト", InstallTitle = "アプリをインストール" },
        ["ko"] = En() with { Title = "기기 설정", DownloadCert = "인증서 다운로드", Test = "연결 테스트", InstallTitle = "앱 설치" },
        ["nl"] = En() with { Title = "Apparaat instellen", DownloadCert = "Certificaat downloaden", Test = "Verbinding testen", InstallTitle = "App installeren" },
        ["pl"] = En() with { Title = "Skonfiguruj urządzenie", DownloadCert = "Pobierz certyfikat", Test = "Sprawdź połączenie", InstallTitle = "Zainstaluj aplikację" },
        ["pt"] = En() with { Title = "Configurar um dispositivo", DownloadCert = "Descarregar certificado", Test = "Testar ligação", InstallTitle = "Instalar a aplicação" },
        ["ru"] = En() with { Title = "Настройка устройства", DownloadCert = "Скачать сертификат", Test = "Проверить соединение", InstallTitle = "Установить приложение" },
        ["th"] = En() with { Title = "ตั้งค่าอุปกรณ์", DownloadCert = "ดาวน์โหลดใบรับรอง", Test = "ทดสอบการเชื่อมต่อ", InstallTitle = "ติดตั้งแอป" },
        ["tr"] = En() with { Title = "Cihazı ayarla", DownloadCert = "Sertifikayı indir", Test = "Bağlantıyı dene", InstallTitle = "Uygulamayı yükle" },
        ["zh"] = En() with { Title = "设置设备", DownloadCert = "下载证书", Test = "测试连接", InstallTitle = "安装应用" },
        ["zh-Hant"] = En() with { Title = "設定裝置", DownloadCert = "下載憑證", Test = "測試連線", InstallTitle = "安裝應用程式" },
    };

    private static Guide En() => new(
        "Set up a device",
        "Connect this device to the same Wi-Fi as the server computer. Guest Wi-Fi often blocks this. This is done once per device for each server computer.",
        "Only continue if this is your own or your workplace's server. Compare the certificate fingerprint with the one in the Sufi Run app, not with the one on this page.",
        "Download iPhone profile",
        "Download certificate",
        "Test connection",
        [
            "Scan the QR code with the Camera app and open the link in Safari.",
            "Tap Download iPhone profile, then Allow.",
            "Open Settings and tap Profile Downloaded. If it is not there, go to General > VPN & Device Management.",
            "Tap Install, enter the passcode, and confirm.",
            "Go to General > About > Certificate Trust Settings and turn on the Sufi Run certificate.",
            "Return to Safari and tap Test connection.",
        ],
        [
            "Scan the QR code with the camera and open the link in Chrome.",
            "Tap Download certificate. Opening the downloaded file does not install it on recent Android versions.",
            "Open Settings, search for CA certificate, and select it. Menu names differ by brand.",
            "Tap Install anyway, confirm the screen lock, and choose the downloaded file.",
            "Return to Chrome and tap Test connection. Android may say the network can be monitored; that notice is normal for any added certificate.",
        ],
        [
            "Type the setup address printed under the QR code into Edge or Chrome.",
            "Select Download certificate and open the file.",
            "Select Install Certificate > Current User > Next.",
            "Choose Place all certificates in the following store > Browse > Trusted Root Certification Authorities.",
            "Select Next > Finish. Compare the thumbprint with the app, then select Yes.",
            "Restart the browser, open the setup address again, and select Test connection.",
        ],
        "Install the app",
        "After Test connection succeeds, open the HTTPS address. The HTTP setup page cannot be installed.",
        [
            "iPhone and iPad: in Safari, tap Share > Add to Home Screen > Add. Open it from the new icon and sign in again.",
            "Android: in Chrome, open the menu and tap Install app or Add to Home screen.",
            "Windows: in Edge, open Apps > Install this site as an app. In Chrome, use the install icon in the address bar.",
        ],
        "The app needs the server computer to be on and reachable. It does not work offline. Each server is a separate app. Changing the name, port, or access mode means installing it again.",
        "If it does not work",
        "Check the Wi-Fi, a VPN or private DNS, the trust step for that device, and whether the computer and server are running.",
        "To remove access, delete the Sufi Run certificate from that device. On iPhone also turn off Certificate Trust Settings. On Windows remove it from Trusted Root Certification Authorities.");
}
