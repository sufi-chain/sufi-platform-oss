namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class SetupTexts
{
    public required string Language { get; init; }
    public required string Title { get; init; }
    public required string ChooseLanguage { get; init; }
    public required string Requirements { get; init; }
    public required string Checking { get; init; }
    public required string Installing { get; init; }
    public required string Ready { get; init; }
    public required string DisplayName { get; init; }
    public required string PublicUrl { get; init; }
    public required string Database { get; init; }
    public required string Connection { get; init; }
    public required string BusinessPack { get; init; }
    public required string AdditionalPacks { get; init; }
    public required string CoreStaffRoles { get; init; }
    public required string CoreOnly { get; init; }
    public required string Start { get; init; }
    public required string Migrating { get; init; }
    public required string StartingHost { get; init; }
    public required string Done { get; init; }
    public required string Failed { get; init; }
    public required string DockerMissing { get; init; }

    public required string UseDocker { get; init; }
    public required string MigratorFailed { get; init; }
    public required string UseShell { get; init; }
    public required string Sqlite { get; init; }
    public required string SqlServer { get; init; }
    public required string PostgreSql { get; init; }
    public required string MySql { get; init; }
    public required string MariaDb { get; init; }
    public required string Mongo { get; init; }

    public static SetupTexts For(string? language)
    {
        var code = Normalize(language);
        return code switch
        {
            "fa" => Fa,
            "ar" => Ar,
            "es" => Es,
            _ => En
        };
    }

    public static string Normalize(string? language)
    {
        var code = (language ?? "en").Trim().ToLowerInvariant();
        if (code.StartsWith("fa", StringComparison.Ordinal)) return "fa";
        if (code.StartsWith("ar", StringComparison.Ordinal)) return "ar";
        if (code.StartsWith("es", StringComparison.Ordinal)) return "es";
        return "en";
    }

    public static bool IsRightToLeft(string? language)
    {
        var code = Normalize(language);
        return code is "fa" or "ar";
    }

    public static readonly SetupTexts En = new()
    {
        Language = "en",
        Title = "SufiOSS setup",
        ChooseLanguage = "Language",
        Requirements = "Requirements",
        Checking = "Checking",
        Installing = "Installing",
        Ready = "Ready",
        DisplayName = "Display name",
        PublicUrl = "Public URL",
        Database = "Database",
        Connection = "Connection string",
        BusinessPack = "Business pack",
        AdditionalPacks = "Additional packs (optional, comma separated)",
        CoreStaffRoles = "Create core staff roles",
        CoreOnly = "No business pack (core staff only)",
        Start = "Start",
        Migrating = "Migrating",
        StartingHost = "Starting host",
        Done = "Ready",
        Failed = "Failed",
        DockerMissing = "Docker is required.",
        UseDocker = "Use Docker for Redis, Qdrant, and this database",
        MigratorFailed = "Database migrate failed. Host was not started.",
        UseShell = "No display. Use the shell setup.",
        Sqlite = "SQLite",
        SqlServer = "SQL Server",
        PostgreSql = "PostgreSQL",
        MySql = "MySQL",
        MariaDb = "MariaDB",
        Mongo = "MongoDB"
    };

    public static readonly SetupTexts Fa = new()
    {
        Language = "fa",
        Title = "راه‌اندازی SufiOSS",
        ChooseLanguage = "زبان",
        Requirements = "پیش‌نیازها",
        Checking = "در حال بررسی",
        Installing = "در حال نصب",
        Ready = "آماده",
        DisplayName = "نام نمایشی",
        PublicUrl = "نشانی عمومی",
        Database = "پایگاه داده",
        Connection = "رشته اتصال",
        BusinessPack = "بسته کسب‌وکار",
        AdditionalPacks = "بسته‌های اضافی (اختیاری، با ویرگول جدا کنید)",
        CoreStaffRoles = "ساخت نقش‌های اصلی کارکنان",
        CoreOnly = "بدون بسته کسب‌وکار (فقط کارکنان اصلی)",
        Start = "شروع",
        Migrating = "در حال مهاجرت",
        StartingHost = "شروع میزبان",
        Done = "آماده",
        Failed = "ناموفق",
        DockerMissing = "Docker لازم است.",
        UseDocker = "استفاده از Docker برای Redis، Qdrant و این پایگاه داده",
        MigratorFailed = "مهاجرت پایگاه ناموفق بود. میزبان شروع نشد.",
        UseShell = "نمایشگر نیست. از راه‌اندازی پوسته‌ای استفاده کنید.",
        Sqlite = "SQLite",
        SqlServer = "SQL Server",
        PostgreSql = "PostgreSQL",
        MySql = "MySQL",
        MariaDb = "MariaDB",
        Mongo = "MongoDB"
    };

    public static readonly SetupTexts Ar = new()
    {
        Language = "ar",
        Title = "إعداد SufiOSS",
        ChooseLanguage = "اللغة",
        Requirements = "المتطلبات",
        Checking = "جار الفحص",
        Installing = "جار التثبيت",
        Ready = "جاهز",
        DisplayName = "الاسم الظاهر",
        PublicUrl = "العنوان العام",
        Database = "قاعدة البيانات",
        Connection = "سلسلة الاتصال",
        BusinessPack = "حزمة الأعمال",
        AdditionalPacks = "حزم إضافية (اختياري، مفصولة بفواصل)",
        CoreStaffRoles = "إنشاء أدوار الموظفين الأساسية",
        CoreOnly = "بلا حزمة أعمال (الموظفون الأساسيون فقط)",
        Start = "بدء",
        Migrating = "جار الترحيل",
        StartingHost = "بدء المضيف",
        Done = "جاهز",
        Failed = "فشل",
        DockerMissing = "Docker مطلوب.",
        UseDocker = "استخدام Docker لـ Redis وQdrant وهذه القاعدة",
        MigratorFailed = "فشل ترحيل القاعدة. لم يبدأ المضيف.",
        UseShell = "لا توجد شاشة. استخدم إعداد الصدفة.",
        Sqlite = "SQLite",
        SqlServer = "SQL Server",
        PostgreSql = "PostgreSQL",
        MySql = "MySQL",
        MariaDb = "MariaDB",
        Mongo = "MongoDB"
    };

    public static readonly SetupTexts Es = new()
    {
        Language = "es",
        Title = "Configuración SufiOSS",
        ChooseLanguage = "Idioma",
        Requirements = "Requisitos",
        Checking = "Comprobando",
        Installing = "Instalando",
        Ready = "Listo",
        DisplayName = "Nombre visible",
        PublicUrl = "URL pública",
        Database = "Base de datos",
        Connection = "Cadena de conexión",
        BusinessPack = "Paquete de negocio",
        AdditionalPacks = "Paquetes adicionales (opcional, separados por comas)",
        CoreStaffRoles = "Crear roles base del personal",
        CoreOnly = "Sin paquete de negocio (solo personal base)",
        Start = "Iniciar",
        Migrating = "Migrando",
        StartingHost = "Iniciando host",
        Done = "Listo",
        Failed = "Error",
        DockerMissing = "Se necesita Docker.",
        UseDocker = "Usar Docker para Redis, Qdrant y esta base de datos",
        MigratorFailed = "Falló la migración. El host no se inició.",
        UseShell = "No hay pantalla. Use la configuración de shell.",
        Sqlite = "SQLite",
        SqlServer = "SQL Server",
        PostgreSql = "PostgreSQL",
        MySql = "MySQL",
        MariaDb = "MariaDB",
        Mongo = "MongoDB"
    };
}
