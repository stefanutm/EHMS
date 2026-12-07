using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using System.Diagnostics;
using System.Text;
using System.Globalization;
using System.Text.Json;

namespace Ehms;

public partial class MainWindow : Window
{
    private static readonly string AuditEventsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS", "audit-events.json");
    private static readonly string[] Modules = ["Overview", "Clients", "Orders", "Services", "Billing", "Support", "Infrastructure", "Products", "Audit log"];

    private static readonly string[][] Orders =
    [
        ["#EH-1048", "Northstar Studio", "VPS · Business", "Dec 7, 2026", "€48.00", "Processing"],
        ["#EH-1047", "Mara Ionescu", "Web · Pro", "Dec 7, 2026", "€12.00", "Active"],
        ["#EH-1046", "Atelier Verde SRL", "Domain · .ro", "Dec 6, 2026", "€9.00", "Awaiting payment"],
        ["#EH-1045", "Pixel & Form", "VPS · Starter", "Dec 6, 2026", "€22.00", "Active"],
    ];
    private readonly DataRepository _repository = new();
    private readonly AttachmentStore _attachments = new();
    private readonly List<string[]> _localAuditEvents = LoadLocalAuditEvents();
    private Bitmap? _avatarBitmap;
    private readonly HashSet<Button> _hoveredNavigation = [];
    private readonly HashSet<Button> _pressedNavigation = [];
    private readonly HashSet<Button> _wiredNavigation = [];
    private string _currentModule = "Overview";
    private TableData? _currentTable;
    private string _language = "en";
    private bool _dark;
    private bool _ready;
    private readonly string _settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS", "preferences.json");

    private static readonly Dictionary<string, string> Romanian = new()
    {
        ["Overview"]="Prezentare generală", ["Clients"]="Clienți", ["Orders"]="Comenzi", ["Services"]="Servicii", ["Billing"]="Facturare", ["Support"]="Suport", ["Infrastructure"]="Infrastructură", ["Products"]="Produse", ["Audit log"]="Jurnal de audit",
        ["WORKSPACE"]="SPAȚIU DE LUCRU", ["OPERATIONS"]="OPERAȚIUNI", ["HOSTING OPERATIONS"]="OPERAȚIUNI HOSTING", ["Platform status"]="Starea platformei", ["All systems operational"]="Toate sistemele funcționează", ["Uptime 99.98% · 30 days"]="Disponibilitate 99,98% · 30 zile", ["Administrator"]="Administrator", ["Workspace"]="Spațiu de lucru", ["Production"]="Producție", ["Good morning, Alexandru"]="Bună dimineața, Alexandru", ["Here’s what’s happening across your hosting business today."]="Iată activitatea de astăzi din compania ta de hosting.", ["Export report"]="Exportă raportul", ["＋  New order"]="＋  Comandă nouă",
        ["Monthly recurring revenue"]="Venit lunar recurent", ["vs last month"]="față de luna trecută", ["Active services"]="Servicii active", ["this month"]="luna aceasta", ["Open tickets"]="Tichete deschise", ["NEEDS ATTENTION"]="NECESITĂ ATENȚIE", ["high priority"]="prioritate ridicată", ["6 high priority"]="6 cu prioritate ridicată", ["unassigned"]="neasignate", ["3 unassigned"]="3 neasignate", ["Pending invoices"]="Facturi în așteptare", ["OVERDUE"]="SCADENTE", ["invoices"]="facturi", ["12 invoices"]="12 facturi", ["overdue"]="scadente", ["4 overdue"]="4 scadente", ["Revenue overview"]="Evoluția veniturilor", ["Recurring revenue across the last 6 months"]="Venituri recurente în ultimele 6 luni", ["Last 6 months  ▾"]="Ultimele 6 luni  ▾", ["Service distribution"]="Distribuția serviciilor", ["By product type"]="După tipul produsului", ["This month"]="Luna aceasta", ["services"]="servicii", ["Web hosting"]="Găzduire web", ["Domains & other"]="Domenii și altele", ["Recent orders"]="Comenzi recente", ["The latest activity across your account"]="Ultima activitate din cont", ["View all orders →"]="Vezi toate comenzile →", ["ORDER"]="COMANDĂ", ["CLIENT"]="CLIENT", ["PRODUCT"]="PRODUS", ["DATE"]="DATA", ["AMOUNT"]="SUMĂ", ["STATUS"]="STARE", ["Renewals due soon"]="Reînnoiri apropiate", ["24 services renew in the next 7 days"]="24 de servicii se reînnoiesc în următoarele 7 zile", ["services renew in the next 7 days"]="servicii se reînnoiesc în următoarele 7 zile", ["Unassigned tickets"]="Tichete neasignate", ["3 tickets are waiting for an owner"]="3 tichete așteaptă un responsabil", ["tickets are waiting for an owner"]="tichete așteaptă un responsabil", ["8 servers healthy · 1 at capacity"]="8 servere funcționale · 1 la capacitate", ["servers healthy"]="servere funcționale", ["at capacity"]="la capacitate", ["Jul"]="Iul", ["Aug"]="Aug", ["Sep"]="Sep", ["Oct"]="Oct", ["Nov"]="Noi", ["Dec"]="Dec", ["Export"]="Exportă CSV", ["Attach CSV/PDF"]="Atașează CSV/PDF", ["Files"]="Fișiere", ["Add file"]="Adaugă fișier", ["Search"]="Caută", ["All records  ▾"]="Toate înregistrările  ▾", ["Showing"]="Se afișează", ["Sample workspace data"]="Date demonstrative", ["MySQL · ehms"]="MySQL · ehms", ["Demo data · MySQL unavailable"]="Date demonstrative · MySQL indisponibil", ["Demo data · MySQL connection lost"]="Date demonstrative · conexiune MySQL pierdută", ["Dark mode"]="Mod întunecat", ["Light mode"]="Mod luminos", ["Active"]="Activ", ["Inactive"]="Inactiv", ["Pending"]="În așteptare", ["Processing"]="În procesare", ["Awaiting payment"]="Așteaptă plata", ["Paid"]="Plătită", ["Unpaid"]="Neplătită", ["Overdue"]="Scadentă", ["Open"]="Deschis", ["In progress"]="În lucru", ["Healthy"]="Funcțional", ["At capacity"]="La capacitate", ["Success"]="Succes", ["Failed"]="Eșuat",
        ["Client"]="Client", ["Type"]="Tip", ["Email"]="E-mail", ["Since"]="Din", ["Order"]="Comandă", ["Product"]="Produs", ["Created"]="Creată", ["Total"]="Total", ["Service"]="Serviciu", ["Renewal"]="Reînnoire", ["Server"]="Server", ["Invoice"]="Factură", ["Issued"]="Emisă", ["Due date"]="Scadență", ["Amount"]="Sumă", ["Ticket"]="Tichet", ["Subject"]="Subiect", ["Priority"]="Prioritate", ["Updated"]="Actualizat", ["Hostname"]="Nume gazdă", ["Location"]="Locație", ["Provider"]="Furnizor", ["CPU"]="CPU", ["Storage"]="Stocare", ["Category"]="Categorie", ["Price"]="Preț", ["Event"]="Eveniment", ["User"]="Utilizator", ["Action"]="Acțiune", ["Entity"]="Entitate", ["Time"]="Oră", ["Individual"]="Persoană fizică", ["Company"]="Companie", ["Manage customer accounts, billing details and account activity."]="Administrează conturile clienților, datele de facturare și activitatea acestora.", ["Review incoming orders and follow them through to service activation."]="Verifică comenzile și urmărește-le până la activarea serviciilor.", ["Monitor provisioned services, renewals and account status."]="Urmărește serviciile active, reînnoirile și starea conturilor.", ["Track invoices, balances and recorded customer payments."]="Urmărește facturile, soldurile și plățile clienților.", ["Triage customer requests and keep each conversation moving."]="Prioritizează solicitările și gestionează conversațiile cu clienții.", ["Review server capacity, availability and hosting providers."]="Verifică resursele serverelor, disponibilitatea și furnizorii.", ["Maintain the hosting catalog, plan details and customer pricing."]="Gestionează catalogul de hosting, pachetele și tarifele.", ["A traceable record of important activity across the workspace."]="Istoricul operațiunilor importante din aplicație.", ["Total clients"]="Total clienți", ["Business accounts"]="Conturi business", ["New registrations"]="Înregistrări noi", ["Orders this month"]="Comenzi luna aceasta", ["Awaiting review"]="În așteptarea verificării", ["Conversion rate"]="Rată de conversie", ["Renewals in 7 days"]="Reînnoiri în 7 zile", ["Suspended"]="Suspendate", ["Revenue this month"]="Venituri luna aceasta", ["Outstanding"]="Restant", ["First response"]="Primul răspuns", ["Resolved today"]="Rezolvate astăzi", ["Servers online"]="Servere online", ["CPU allocated"]="CPU alocat", ["Storage used"]="Stocare utilizată", ["Catalog products"]="Produse în catalog", ["Available"]="Disponibile", ["Most popular"]="Cel mai popular", ["Events today"]="Evenimente astăzi", ["Staff actions"]="Acțiuni personal", ["Security events"]="Evenimente de securitate", ["＋  Add client"]="＋  Adaugă client", ["＋  Add order"]="＋  Adaugă comandă", ["＋  Add service"]="＋  Adaugă serviciu", ["＋  Add billing"]="＋  Adaugă facturare", ["＋  Add support"]="＋  Adaugă tichet", ["＋  Add product"]="＋  Adaugă produs", ["＋  Add server"]="＋  Adaugă server", ["Attach CSV or PDF"]="Atașează CSV sau PDF", ["Attached files"]="Fișiere atașate", ["Module attachments"]="Fișierele modulului", ["Close"]="Închide", ["Could not attach file"]="Fișierul nu a putut fi atașat", ["Export complete"]="Export finalizat", ["The CSV file was saved."]="Fișierul CSV a fost salvat.", ["Export CSV"]="Exportă CSV", ["Add client"]="Adaugă client", ["Add order"]="Adaugă comandă", ["Add service"]="Adaugă serviciu", ["Add invoice"]="Adaugă factură", ["Add support"]="Adaugă tichet", ["Add product"]="Adaugă produs", ["Add server"]="Adaugă server"
    };

    private static readonly Dictionary<string, string> RomanianExtras = new()
    {
        ["＋  Add event"]="＋  Adaugă eveniment", ["Add event"]="Adaugă eveniment", ["Event / action"]="Eveniment / acțiune",
        ["Related entity"]="Entitate asociată", ["Saved on this computer"]="Salvat local pe acest calculator",
        ["Save event"]="Salvează evenimentul", ["Cancel"]="Anulează", ["Choose profile photo"]="Alege fotografia de profil",
        ["Event details are required."]="Completează detaliile evenimentului.", ["Change profile photo"]="Schimbă fotografia de profil"
    };

    private static readonly Dictionary<string, Dictionary<string, string>> ExtraLanguages = new()
    {
        ["de"] = new() { ["Overview"]="Übersicht", ["Clients"]="Kunden", ["Orders"]="Bestellungen", ["Services"]="Dienste", ["Billing"]="Abrechnung", ["Support"]="Support", ["Infrastructure"]="Infrastruktur", ["Products"]="Produkte", ["Audit log"]="Audit-Protokoll", ["WORKSPACE"]="ARBEITSBEREICH", ["OPERATIONS"]="BETRIEB", ["Workspace"]="Arbeitsbereich", ["Good morning, Alexandru"]="Guten Morgen, Alexandru", ["Here’s what’s happening across your hosting business today."]="Das passiert heute in Ihrem Hosting-Unternehmen.", ["Export report"]="Bericht exportieren", ["＋  New order"]="＋  Neue Bestellung", ["Monthly recurring revenue"]="Monatlich wiederkehrender Umsatz", ["Active services"]="Aktive Dienste", ["Open tickets"]="Offene Tickets", ["Pending invoices"]="Offene Rechnungen", ["Revenue overview"]="Umsatzübersicht", ["Service distribution"]="Dienstverteilung", ["Recent orders"]="Letzte Bestellungen", ["View all orders →"]="Alle Bestellungen →", ["Dark mode"]="Dunkelmodus", ["Light mode"]="Hellmodus", ["Search"]="Suchen", ["Export"]="Exportieren", ["Files"]="Dateien", ["Close"]="Schließen" },
        ["es"] = new() { ["Overview"]="Resumen", ["Clients"]="Clientes", ["Orders"]="Pedidos", ["Services"]="Servicios", ["Billing"]="Facturación", ["Support"]="Soporte", ["Infrastructure"]="Infraestructura", ["Products"]="Productos", ["Audit log"]="Registro de auditoría", ["WORKSPACE"]="ESPACIO DE TRABAJO", ["OPERATIONS"]="OPERACIONES", ["Workspace"]="Espacio de trabajo", ["Good morning, Alexandru"]="Buenos días, Alexandru", ["Here’s what’s happening across your hosting business today."]="Esto es lo que ocurre hoy en tu empresa de hosting.", ["Export report"]="Exportar informe", ["＋  New order"]="＋  Nuevo pedido", ["Monthly recurring revenue"]="Ingresos recurrentes mensuales", ["Active services"]="Servicios activos", ["Open tickets"]="Tickets abiertos", ["Pending invoices"]="Facturas pendientes", ["Revenue overview"]="Resumen de ingresos", ["Service distribution"]="Distribución de servicios", ["Recent orders"]="Pedidos recientes", ["View all orders →"]="Ver todos los pedidos →", ["Dark mode"]="Modo oscuro", ["Light mode"]="Modo claro", ["Search"]="Buscar", ["Export"]="Exportar", ["Files"]="Archivos", ["Close"]="Cerrar" },
        ["fr"] = new() { ["Overview"]="Vue d’ensemble", ["Clients"]="Clients", ["Orders"]="Commandes", ["Services"]="Services", ["Billing"]="Facturation", ["Support"]="Assistance", ["Infrastructure"]="Infrastructure", ["Products"]="Produits", ["Audit log"]="Journal d’audit", ["WORKSPACE"]="ESPACE DE TRAVAIL", ["OPERATIONS"]="OPÉRATIONS", ["Workspace"]="Espace de travail", ["Good morning, Alexandru"]="Bonjour, Alexandru", ["Here’s what’s happening across your hosting business today."]="Voici l’activité du jour de votre entreprise d’hébergement.", ["Export report"]="Exporter le rapport", ["＋  New order"]="＋  Nouvelle commande", ["Monthly recurring revenue"]="Revenu mensuel récurrent", ["Active services"]="Services actifs", ["Open tickets"]="Tickets ouverts", ["Pending invoices"]="Factures en attente", ["Revenue overview"]="Aperçu des revenus", ["Service distribution"]="Répartition des services", ["Recent orders"]="Commandes récentes", ["View all orders →"]="Voir toutes les commandes →", ["Dark mode"]="Mode sombre", ["Light mode"]="Mode clair", ["Search"]="Rechercher", ["Export"]="Exporter", ["Files"]="Fichiers", ["Close"]="Fermer" },
        ["it"] = new() { ["Overview"]="Panoramica", ["Clients"]="Clienti", ["Orders"]="Ordini", ["Services"]="Servizi", ["Billing"]="Fatturazione", ["Support"]="Assistenza", ["Infrastructure"]="Infrastruttura", ["Products"]="Prodotti", ["Audit log"]="Registro attività", ["WORKSPACE"]="AREA DI LAVORO", ["OPERATIONS"]="OPERAZIONI", ["Workspace"]="Area di lavoro", ["Good morning, Alexandru"]="Buongiorno, Alexandru", ["Here’s what’s happening across your hosting business today."]="Ecco le attività di oggi della tua azienda di hosting.", ["Export report"]="Esporta report", ["＋  New order"]="＋  Nuovo ordine", ["Monthly recurring revenue"]="Ricavi ricorrenti mensili", ["Active services"]="Servizi attivi", ["Open tickets"]="Ticket aperti", ["Pending invoices"]="Fatture in sospeso", ["Revenue overview"]="Panoramica dei ricavi", ["Service distribution"]="Distribuzione dei servizi", ["Recent orders"]="Ordini recenti", ["View all orders →"]="Vedi tutti gli ordini →", ["Dark mode"]="Modalità scura", ["Light mode"]="Modalità chiara", ["Search"]="Cerca", ["Export"]="Esporta", ["Files"]="File", ["Close"]="Chiudi" },
        ["pt"] = new() { ["Overview"]="Visão geral", ["Clients"]="Clientes", ["Orders"]="Pedidos", ["Services"]="Serviços", ["Billing"]="Faturação", ["Support"]="Suporte", ["Infrastructure"]="Infraestrutura", ["Products"]="Produtos", ["Audit log"]="Registo de auditoria", ["WORKSPACE"]="ÁREA DE TRABALHO", ["OPERATIONS"]="OPERAÇÕES", ["Workspace"]="Área de trabalho", ["Good morning, Alexandru"]="Bom dia, Alexandru", ["Here’s what’s happening across your hosting business today."]="Veja a atividade de hoje na sua empresa de alojamento.", ["Export report"]="Exportar relatório", ["＋  New order"]="＋  Novo pedido", ["Monthly recurring revenue"]="Receita recorrente mensal", ["Active services"]="Serviços ativos", ["Open tickets"]="Pedidos de suporte abertos", ["Pending invoices"]="Faturas pendentes", ["Revenue overview"]="Visão geral da receita", ["Service distribution"]="Distribuição dos serviços", ["Recent orders"]="Pedidos recentes", ["View all orders →"]="Ver todos os pedidos →", ["Dark mode"]="Modo escuro", ["Light mode"]="Modo claro", ["Search"]="Pesquisar", ["Export"]="Exportar", ["Files"]="Ficheiros", ["Close"]="Fechar" },
        ["pl"] = new() { ["Overview"]="Przegląd", ["Clients"]="Klienci", ["Orders"]="Zamówienia", ["Services"]="Usługi", ["Billing"]="Rozliczenia", ["Support"]="Pomoc", ["Infrastructure"]="Infrastruktura", ["Products"]="Produkty", ["Audit log"]="Dziennik audytu", ["WORKSPACE"]="OBSZAR ROBOCZY", ["OPERATIONS"]="OPERACJE", ["Workspace"]="Obszar roboczy", ["Good morning, Alexandru"]="Dzień dobry, Alexandru", ["Here’s what’s happening across your hosting business today."]="Dzisiejsza aktywność Twojej firmy hostingowej.", ["Export report"]="Eksportuj raport", ["＋  New order"]="＋  Nowe zamówienie", ["Monthly recurring revenue"]="Miesięczny przychód cykliczny", ["Active services"]="Aktywne usługi", ["Open tickets"]="Otwarte zgłoszenia", ["Pending invoices"]="Oczekujące faktury", ["Revenue overview"]="Przegląd przychodów", ["Service distribution"]="Podział usług", ["Recent orders"]="Ostatnie zamówienia", ["View all orders →"]="Zobacz wszystkie zamówienia →", ["Dark mode"]="Tryb ciemny", ["Light mode"]="Tryb jasny", ["Search"]="Szukaj", ["Export"]="Eksportuj", ["Files"]="Pliki", ["Close"]="Zamknij" },
        ["tr"] = new() { ["Overview"]="Genel bakış", ["Clients"]="Müşteriler", ["Orders"]="Siparişler", ["Services"]="Hizmetler", ["Billing"]="Faturalandırma", ["Support"]="Destek", ["Infrastructure"]="Altyapı", ["Products"]="Ürünler", ["Audit log"]="Denetim kaydı", ["WORKSPACE"]="ÇALIŞMA ALANI", ["OPERATIONS"]="İŞLEMLER", ["Workspace"]="Çalışma alanı", ["Good morning, Alexandru"]="Günaydın, Alexandru", ["Here’s what’s happening across your hosting business today."]="Hosting işletmenizde bugün olanlar.", ["Export report"]="Raporu dışa aktar", ["＋  New order"]="＋  Yeni sipariş", ["Monthly recurring revenue"]="Aylık yinelenen gelir", ["Active services"]="Etkin hizmetler", ["Open tickets"]="Açık destek talepleri", ["Pending invoices"]="Bekleyen faturalar", ["Revenue overview"]="Gelir özeti", ["Service distribution"]="Hizmet dağılımı", ["Recent orders"]="Son siparişler", ["View all orders →"]="Tüm siparişleri gör →", ["Dark mode"]="Koyu tema", ["Light mode"]="Açık tema", ["Search"]="Ara", ["Export"]="Dışa aktar", ["Files"]="Dosyalar", ["Close"]="Kapat" },
        ["nl"] = new() { ["Overview"]="Overzicht", ["Clients"]="Klanten", ["Orders"]="Bestellingen", ["Services"]="Diensten", ["Billing"]="Facturatie", ["Support"]="Ondersteuning", ["Infrastructure"]="Infrastructuur", ["Products"]="Producten", ["Audit log"]="Auditlogboek", ["WORKSPACE"]="WERKRUIMTE", ["OPERATIONS"]="BEHEER", ["Workspace"]="Werkruimte", ["Good morning, Alexandru"]="Goedemorgen, Alexandru", ["Here’s what’s happening across your hosting business today."]="Dit gebeurt er vandaag binnen je hostingbedrijf.", ["Export report"]="Rapport exporteren", ["＋  New order"]="＋  Nieuwe bestelling", ["Monthly recurring revenue"]="Maandelijks terugkerende omzet", ["Active services"]="Actieve diensten", ["Open tickets"]="Openstaande tickets", ["Pending invoices"]="Openstaande facturen", ["Revenue overview"]="Omzetoverzicht", ["Service distribution"]="Verdeling van diensten", ["Recent orders"]="Recente bestellingen", ["View all orders →"]="Alle bestellingen bekijken →", ["Dark mode"]="Donkere modus", ["Light mode"]="Lichte modus", ["Search"]="Zoeken", ["Export"]="Exporteren", ["Files"]="Bestanden", ["Close"]="Sluiten" },
        ["uk"] = new() { ["Overview"]="Огляд", ["Clients"]="Клієнти", ["Orders"]="Замовлення", ["Services"]="Послуги", ["Billing"]="Оплата", ["Support"]="Підтримка", ["Infrastructure"]="Інфраструктура", ["Products"]="Продукти", ["Audit log"]="Журнал аудиту", ["WORKSPACE"]="РОБОЧИЙ ПРОСТІР", ["OPERATIONS"]="ОПЕРАЦІЇ", ["Workspace"]="Робочий простір", ["Good morning, Alexandru"]="Доброго ранку, Александру", ["Here’s what’s happening across your hosting business today."]="Сьогоднішня активність вашої хостинг-компанії.", ["Export report"]="Експортувати звіт", ["＋  New order"]="＋  Нове замовлення", ["Monthly recurring revenue"]="Щомісячний регулярний дохід", ["Active services"]="Активні послуги", ["Open tickets"]="Відкриті заявки", ["Pending invoices"]="Неоплачені рахунки", ["Revenue overview"]="Огляд доходів", ["Service distribution"]="Розподіл послуг", ["Recent orders"]="Останні замовлення", ["View all orders →"]="Переглянути всі замовлення →", ["Dark mode"]="Темна тема", ["Light mode"]="Світла тема", ["Search"]="Пошук", ["Export"]="Експорт", ["Files"]="Файли", ["Close"]="Закрити" },
        ["ru"] = new() { ["Overview"]="Обзор", ["Clients"]="Клиенты", ["Orders"]="Заказы", ["Services"]="Услуги", ["Billing"]="Оплата", ["Support"]="Поддержка", ["Infrastructure"]="Инфраструктура", ["Products"]="Продукты", ["Audit log"]="Журнал аудита", ["WORKSPACE"]="РАБОЧЕЕ ПРОСТРАНСТВО", ["OPERATIONS"]="ОПЕРАЦИИ", ["Workspace"]="Рабочее пространство", ["Good morning, Alexandru"]="Доброе утро, Александру", ["Here’s what’s happening across your hosting business today."]="Сегодняшняя активность вашей хостинг-компании.", ["Export report"]="Экспорт отчёта", ["＋  New order"]="＋  Новый заказ", ["Monthly recurring revenue"]="Ежемесячный регулярный доход", ["Active services"]="Активные услуги", ["Open tickets"]="Открытые обращения", ["Pending invoices"]="Неоплаченные счета", ["Revenue overview"]="Обзор доходов", ["Service distribution"]="Распределение услуг", ["Recent orders"]="Последние заказы", ["View all orders →"]="Все заказы →", ["Dark mode"]="Тёмная тема", ["Light mode"]="Светлая тема", ["Search"]="Поиск", ["Export"]="Экспорт", ["Files"]="Файлы", ["Close"]="Закрыть" }
    };

    public MainWindow()
    {
        InitializeComponent();
        LoadAvatar();
        BuildOrders();
        LoadPreferences();
        _ready = true;
        ApplyLanguageToTree();
        ApplyThemeToTree();
        Loaded += async (_, _) =>
        {
            await _repository.ProbeAsync();
            if (_repository.IsAvailable)
            {
                var summary = await _repository.LoadDashboardAsync();
                if (summary is not null)
                {
                    MrrValue.Text = summary.MonthlyRevenue;
                    ActiveServicesValue.Text = summary.ActiveServices;
                    OpenTicketsValue.Text = summary.OpenTickets;
                    PendingInvoicesValue.Text = summary.InvoiceBalance;
                    MrrTrend.IsVisible = ServiceTrend.IsVisible = TicketTrend.IsVisible = InvoiceTrend.IsVisible = false;
                    DashboardCharts.IsVisible = DemoNotices.IsVisible = false;
                    var orders = await _repository.LoadAsync("Orders");
                    if (orders is not null) BuildOrders(orders.Rows);
                }
            }
        };
    }

    private async void Navigate_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string module } || !Modules.Contains(module)) return;
        _currentModule = module;
        ApplyNavigationStyles();
        Breadcrumb.Text = T(module);
        Dashboard.IsVisible = module == "Overview";
        ModulePage.IsVisible = module != "Overview";
        if (module != "Overview") await BuildModuleAsync(module);
    }

    private async void NewOrder_Click(object? sender, RoutedEventArgs e) => await ShowNotice("New order", "Order intake is ready for the connected EHMS service layer.");

    private async void Avatar_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose profile photo", AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Images") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp"] }]
        });
        if (files.Count == 0) return;
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS");
            Directory.CreateDirectory(folder);
            foreach (var old in Directory.EnumerateFiles(folder, "avatar.*")) File.Delete(old);
            var extension = Path.GetExtension(files[0].Name).ToLowerInvariant();
            var destination = Path.Combine(folder, "avatar" + extension);
            await using (var source = await files[0].OpenReadAsync())
            await using (var output = File.Create(destination)) await source.CopyToAsync(output);
            _avatarBitmap?.Dispose();
            _avatarBitmap = new Bitmap(destination);
            AvatarImage.Source = _avatarBitmap;
            AvatarImage.IsVisible = true;
            AvatarInitials.IsVisible = false;
        }
        catch (Exception ex) { await ShowNotice("Profile photo", ex.Message); }
    }

    private void LoadAvatar()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS");
        var path = new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Select(x => Path.Combine(folder, "avatar" + x)).FirstOrDefault(File.Exists);
        if (path is null) return;
        try
        {
            _avatarBitmap = new Bitmap(path);
            AvatarImage.Source = _avatarBitmap;
            AvatarImage.IsVisible = true;
            AvatarInitials.IsVisible = false;
        }
        catch { }
    }

    private void BuildOrders(IEnumerable<string[]>? rows = null)
    {
        OrderRows.Children.Clear();
        foreach (var order in rows ?? Orders)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("1.25*,1.4*,1*,1*,1*,.8*"), Margin = new Thickness(18, 12) };
            for (var i = 0; i < order.Length; i++)
            {
                var cell = new TextBlock { Text = order[i], FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Foreground = i == 0 ? Brush("#68452E") : Brush("#526071"), FontWeight = i == 0 ? FontWeight.SemiBold : FontWeight.Normal };
                if (i == 5) cell.Foreground = Brush(order[i] == "Active" ? "#287A5D" : order[i] == "Processing" ? "#A16B2B" : "#8B6A50");
                Grid.SetColumn(cell, i);
                row.Children.Add(cell);
            }
            OrderRows.Children.Add(new Border { BorderBrush = Brush("#EDF0F2"), BorderThickness = new Thickness(0, 1, 0, 0), Child = row });
        }
    }

    private async Task BuildModuleAsync(string module)
    {
        ModulePage.Children.Clear();
        var (description, demoHeaders, demoRows) = ModuleData(module);
        _currentTable = await _repository.LoadAsync(module) ?? new TableData(demoHeaders, demoRows, CountFor(module));
        if (module == "Audit log" && _localAuditEvents.Count > 0)
            _currentTable = _currentTable with { Rows = _localAuditEvents.AsEnumerable().Reverse().Concat(_currentTable.Rows).ToArray(), TotalCount = _currentTable.TotalCount + _localAuditEvents.Count };
        var headers = _currentTable.Headers;
        var rows = _currentTable.Rows;
        ModulePage.Children.Add(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto"),
            Children =
            {
                new StackPanel { Spacing = 5, Children = { TitleText(T(module)), new TextBlock { Text = T(description), FontSize = 13, Foreground = Brush("#778394") } } },
                PlaceAt(ActionButton(T("Attach CSV/PDF"), "quiet", AttachModule_Click, new Thickness(0,0,8,0)), 1),
                PlaceAt(ActionButton(T("Export"), "quiet", ExportCsv_Click, new Thickness(0,0,8,0)), 2),
                PlaceAt(ActionButton("＋  Add " + T(Singular(module)), "primary", AddRecord_Click), 3)
            }
        });

        var metrics = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };
        metrics.IsVisible = !_repository.IsAvailable;
        var metricValues = module switch
        {
            "Clients" => new[] { ("Total clients", "842", "+18 this month"), ("Business accounts", "126", "15% of client base"), ("New registrations", "24", "Last 30 days") },
            "Orders" => new[] { ("Orders this month", "96", "+12.4% vs November"), ("Awaiting review", "7", "2 need attention"), ("Conversion rate", "68%", "From inquiries") },
            "Services" => new[] { ("Active services", "1,284", "+34 this month"), ("Renewals in 7 days", "24", "Across 18 clients"), ("Suspended", "6", "Payment required") },
            "Billing" => new[] { ("Revenue this month", "€24,680", "+8.2% vs November"), ("Outstanding", "€3,420", "12 invoices"), ("Overdue", "€860", "4 invoices") },
            "Support" => new[] { ("Open tickets", "18", "6 high priority"), ("First response", "42 min", "Average this week"), ("Resolved today", "11", "92% within SLA") },
            "Infrastructure" => new[] { ("Servers online", "8 / 9", "1 nearing capacity"), ("CPU allocated", "64%", "Across all nodes"), ("Storage used", "71%", "2.4 TB of 3.4 TB") },
            "Products" => new[] { ("Catalog products", "18", "Across 5 categories"), ("Available", "16", "2 hidden from sale"), ("Most popular", "Web Pro", "32 orders this month") },
            _ => new[] { ("Events today", "146", "+9% vs weekly average"), ("Staff actions", "82", "Across 6 users"), ("Security events", "3", "All reviewed") }
        };
        for (var i = 0; i < metricValues.Length; i++)
        {
            var (label, value, note) = metricValues[i];
            var card = new StackPanel { Spacing = 11, Children = { new TextBlock { Text = label, FontSize = 11, Foreground = Brush("#758194") }, new TextBlock { Text = value, FontSize = 24, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = note, FontSize = 11, Foreground = Brush("#278060") } } };
            metrics.Children.Add(new Border { Margin = new Thickness(i == 0 ? 0 : 7, 0, i == 2 ? 0 : 7, 0), Background = Brush("#F9F5EF"), BorderBrush = Brush("#E7EBEF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(17), Child = card });
            Grid.SetColumn(metrics.Children[^1], i);
        }
        ModulePage.Children.Add(metrics);

        var search = new TextBox { Watermark = T("Search") + " " + T(module).ToLowerInvariant() + "…", Width = 260, Height = 36, VerticalContentAlignment = VerticalAlignment.Center };
        var filter = new Button { Content = T("All records  ▾"), Classes = { "quiet" }, Height = 36 };
        ModulePage.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { search, filter } });

        var table = new StackPanel();
        var heading = new Grid { ColumnDefinitions = ColumnWidths(headers.Length + 1) };
        for (var i = 0; i < headers.Length; i++)
        {
            var text = new TextBlock { Text = T(headers[i]).ToUpperInvariant(), FontSize = 9, FontWeight = FontWeight.SemiBold, Foreground = Brush("#8993A1") };
            Grid.SetColumn(text, i);
            heading.Children.Add(text);
        }
        var filesHeading = new TextBlock { Text = T("Files").ToUpperInvariant(), FontSize = 9, FontWeight = FontWeight.SemiBold, Foreground = Brush("#8993A1") };
        Grid.SetColumn(filesHeading, headers.Length);
        heading.Children.Add(filesHeading);
        table.Children.Add(new Border { Background = Brush("#F8F9FA"), Padding = new Thickness(18, 12), Child = heading });
        foreach (var values in rows)
        {
            var line = new Grid { ColumnDefinitions = ColumnWidths(headers.Length + 1), Margin = new Thickness(18, 11) };
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i];
                Control cell;
                if (i == values.Length - 1 && IsStatus(value))
                {
                    var color = StatusColor(value);
                    cell = new Border { Background = Brush(StatusBackground(value)), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 4), HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = value, Foreground = Brush(color), FontSize = 10, FontWeight = FontWeight.SemiBold } };
                }
                else cell = new TextBlock { Text = T(value), FontSize = 11, Foreground = Brush(i == 0 ? "#68452E" : "#526071"), FontWeight = i == 0 ? FontWeight.SemiBold : FontWeight.Normal, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(cell, i);
                line.Children.Add(cell);
            }
            var key = values[0];
            var fileButton = new Button { Content = $"＋  {_attachments.For(module, key).Count}", Tag = key, Classes = { "quiet" }, Padding = new Thickness(7, 4), FontSize = 10 };
            fileButton.Click += AttachRecord_Click;
            Grid.SetColumn(fileButton, headers.Length);
            line.Children.Add(fileButton);
            var rowBorder = new Border { Tag = string.Join(" ", values), BorderBrush = Brush("#EDF0F2"), BorderThickness = new Thickness(0, 1, 0, 0), Child = line };
            table.Children.Add(rowBorder);
        }
        search.TextChanged += (_, _) =>
        {
            var filterText = search.Text?.Trim() ?? "";
            foreach (var child in table.Children.OfType<Border>().Skip(1))
                child.IsVisible = string.IsNullOrWhiteSpace(filterText) || child.Tag?.ToString()?.Contains(filterText, StringComparison.OrdinalIgnoreCase) == true;
        };
        ModulePage.Children.Add(new Border { Background = Brush("#F9F5EF"), BorderBrush = Brush("#E7EBEF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = table });
        ModulePage.Children.Add(new TextBlock { Text = $"{T("Showing")} {rows.Length} / {_currentTable.TotalCount}", FontSize = 10, Foreground = Brush("#8993A1"), Margin = new Thickness(2, 0) });
        var moduleFiles = _attachments.For(module, "_module");
        if (moduleFiles.Count > 0)
        {
            var filesButton = new Button { Content = $"{T("Module attachments")} · {moduleFiles.Count}", Classes = { "quiet" }, HorizontalAlignment = HorizontalAlignment.Left };
            filesButton.Click += async (_, _) => await ShowAttachmentsAsync(module, "_module", moduleFiles);
            ModulePage.Children.Add(filesButton);
        }
        if (_dark) ThemeControl(ModulePage);
        if (_language == "ro") ApplyLanguage(ModulePage);
    }

    private static string Singular(string module) => module switch { "Clients" => "client", "Orders" => "order", "Services" => "service", "Products" => "product", "Audit log" => "event", "Infrastructure" => "server", _ => module.TrimEnd('s').ToLowerInvariant() };
    private static int CountFor(string module) => module switch { "Clients" => 842, "Orders" => 96, "Services" => 1284, "Billing" => 236, "Support" => 18, "Infrastructure" => 9, "Products" => 18, _ => 146 };
    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
    private static ColumnDefinitions ColumnWidths(int count) => new(string.Join(",", Enumerable.Repeat("*", count)));
    private static T PlaceAt<T>(T control, int column) where T : Control { Grid.SetColumn(control, column); return control; }
    private static Button ActionButton(string content, string style, EventHandler<RoutedEventArgs> handler, Thickness? margin = null)
    {
        var button = new Button { Content = content, VerticalAlignment = VerticalAlignment.Center, Margin = margin ?? new Thickness(0) };
        button.Classes.Add(style);
        button.Click += handler;
        return button;
    }
    private static TextBlock TitleText(string title)
    {
        var text = new TextBlock { Text = title, FontSize = 27 };
        text.Classes.Add("page-title");
        return text;
    }
    private static bool IsStatus(string value) => new[] { "Active", "Processing", "Awaiting payment", "In progress", "Open", "Overdue", "Healthy", "At capacity", "Paid", "Unpaid", "Suspended", "Resolved", "High", "Medium", "Low", "Success", "Failed" }.Contains(value);
    private static string StatusColor(string value) => value switch { "Active" or "Healthy" or "Paid" or "Resolved" or "Success" => "#287A5D", "Processing" or "In progress" or "At capacity" or "Medium" => "#A16B2B", "Awaiting payment" or "Overdue" or "Unpaid" or "Suspended" or "Failed" or "High" => "#B35858", _ => "#8B6A50" };
    private static string StatusBackground(string value) => value switch { "Active" or "Healthy" or "Paid" or "Resolved" or "Success" => "#E9F5F0", "Processing" or "In progress" or "At capacity" or "Medium" => "#FFF3E8", "Awaiting payment" or "Overdue" or "Unpaid" or "Suspended" or "Failed" or "High" => "#F9ECEC", _ => "#EDF1F6" };

    private async void AddRecord_Click(object? sender, RoutedEventArgs e)
    {
        if (_currentModule == "Audit log") await AddAuditEventAsync();
        else await ShowNotice(T("Add " + Singular(_currentModule)), T("This prototype is connected read-only. Add or edit records through the EHMS service layer."));
    }

    private async Task AddAuditEventAsync()
    {
        var fieldBackground = Brush(_dark ? "#3A2A20" : "#FFFFFF");
        var fieldForeground = Brush(_dark ? "#F4EEE7" : "#18212F");
        var fieldBorder = Brush(_dark ? "#5A4434" : "#D9E0E7");
        var action = new TextBox { Watermark = T("e.g. Manual account review"), MinWidth = 340, Background = fieldBackground, Foreground = fieldForeground, BorderBrush = fieldBorder };
        var entity = new TextBox { Watermark = T("e.g. CL-00482"), MinWidth = 340, Background = fieldBackground, Foreground = fieldForeground, BorderBrush = fieldBorder };
        var status = new ComboBox { ItemsSource = new[] { "Success", "Failed" }, SelectedIndex = 0, MinWidth = 340, Background = fieldBackground, Foreground = fieldForeground, BorderBrush = fieldBorder };
        var validation = new TextBlock { Foreground = Brush("#B35858"), FontSize = 11, IsVisible = false };
        var dialog = new Window { Title = T("Add event"), Width = 430, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush(_dark ? "#2C221B" : "#F9F5EF") };
        var save = new Button { Content = T("Save event"), Classes = { "primary" } };
        var cancel = new Button { Content = T("Cancel"), Classes = { "quiet" } };
        cancel.Click += (_, _) => dialog.Close();
        save.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(action.Text) || string.IsNullOrWhiteSpace(entity.Text))
            {
                validation.Text = T("Event details are required.");
                validation.IsVisible = true;
                return;
            }
            var row = new[] { $"#AU-L{DateTime.Now:yyMMddHHmmssfff}", "Alexandru Marin", action.Text.Trim(), entity.Text.Trim(), DateTime.Now.ToString("HH:mm"), status.SelectedItem?.ToString() ?? "Success" };
            _localAuditEvents.Add(row);
            Directory.CreateDirectory(Path.GetDirectoryName(AuditEventsPath)!);
            await File.WriteAllTextAsync(AuditEventsPath, JsonSerializer.Serialize(_localAuditEvents, new JsonSerializerOptions { WriteIndented = true }));
            dialog.Close();
            await BuildModuleAsync("Audit log");
        };
        var form = new StackPanel { Margin = new Thickness(24), Spacing = 9 };
        form.Children.Add(new TextBlock { Text = T("Event / action"), FontWeight = FontWeight.SemiBold, FontSize = 12 });
        form.Children.Add(action);
        form.Children.Add(new TextBlock { Text = T("Related entity"), FontWeight = FontWeight.SemiBold, FontSize = 12, Margin = new Thickness(0, 7, 0, 0) });
        form.Children.Add(entity);
        form.Children.Add(new TextBlock { Text = T("Status"), FontWeight = FontWeight.SemiBold, FontSize = 12, Margin = new Thickness(0, 7, 0, 0) });
        form.Children.Add(status);
        form.Children.Add(new TextBlock { Text = T("Saved on this computer"), Foreground = Brush("#8993A1"), FontSize = 11, Margin = new Thickness(0, 4, 0, 0) });
        form.Children.Add(validation);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0), Children = { cancel, save } };
        form.Children.Add(actions);
        dialog.Content = form;
        await dialog.ShowDialog(this);
    }

    private async void ExportCsv_Click(object? sender, RoutedEventArgs e)
    {
        if (_currentTable is null) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = T("Export CSV"), SuggestedFileName = $"ehms-{SafeFile(_currentModule)}.csv", DefaultExtension = "csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }]
        });
        if (file is null) return;
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteLineAsync(string.Join(",", _currentTable.Headers.Select(Csv)));
        foreach (var row in _currentTable.Rows) await writer.WriteLineAsync(string.Join(",", row.Select(Csv)));
        await writer.FlushAsync();
        await ShowNotice(T("Export complete"), T("The CSV file was saved."));
    }

    private async void AttachModule_Click(object? sender, RoutedEventArgs e) => await PickAndSaveAsync(_currentModule, "_module");

    private async void AttachRecord_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string key }) return;
        var existing = _attachments.For(_currentModule, key);
        if (existing.Count > 0) await ShowAttachmentsAsync(_currentModule, key, existing);
        else await PickAndSaveAsync(_currentModule, key);
    }

    private async Task ShowAttachmentsAsync(string module, string key, IReadOnlyList<SavedAttachment> existing)
    {
        var dialog = new Window { Title = T("Files") + " · " + key, Width = 480, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush("#F9F5EF") };
        var content = new StackPanel { Margin = new Thickness(22), Spacing = 10 };
        content.Children.Add(new TextBlock { Text = T("Attached files"), FontSize = 17, FontWeight = FontWeight.SemiBold });
        foreach (var item in existing)
        {
            var open = new Button { Content = $"{item.FileName}   ·   {item.AddedAt:g}", Classes = { "quiet" }, HorizontalContentAlignment = HorizontalAlignment.Left };
            open.Click += (_, _) => { try { Process.Start(new ProcessStartInfo(_attachments.Resolve(item)) { UseShellExecute = true }); } catch { } };
            content.Children.Add(open);
        }
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var add = new Button { Content = T("Add file"), Classes = { "primary" } };
        add.Click += async (_, _) => { dialog.Close(); await PickAndSaveAsync(module, key); };
        var close = new Button { Content = T("Close"), Classes = { "quiet" } };
        close.Click += (_, _) => dialog.Close();
        actions.Children.Add(add); actions.Children.Add(close); content.Children.Add(actions);
        dialog.Content = content;
        await dialog.ShowDialog(this);
    }

    private async Task PickAndSaveAsync(string module, string key)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = T("Attach CSV or PDF"), AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType("CSV or PDF") { Patterns = ["*.csv", "*.pdf"] }]
        });
        foreach (var file in files)
        {
            try
            {
                await using var stream = await file.OpenReadAsync();
                await _attachments.SaveAsync(module, key, file.Name, stream);
            }
            catch (Exception ex) { await ShowNotice(T("Could not attach file"), ex.Message); }
        }
        if (ModulePage.IsVisible) await BuildModuleAsync(module);
    }

    private async void Language_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_ready || LanguageBox.SelectedItem is not ComboBoxItem { Tag: string tag }) return;
        _language = tag;
        ApplyLanguageToTree();
        SavePreferences();
        if (_currentModule != "Overview") await BuildModuleAsync(_currentModule);
    }

    private void Theme_Click(object? sender, RoutedEventArgs e)
    {
        _dark = !_dark;
        ApplyThemeToTree();
        SavePreferences();
        if (ThemeButton is not null) ThemeButton.Content = _dark ? "☀️" : "🌙";
    }

    private void LoadPreferences()
    {
        try
        {
            var prefs = JsonDocument.Parse(File.ReadAllText(_settingsPath)).RootElement;
            _dark = prefs.TryGetProperty("Dark", out var d) && d.GetBoolean();
            _language = prefs.TryGetProperty("Language", out var l) ? l.GetString() ?? "en" : "en";
            var storedLanguage = _language;
            var index = LanguageBox.Items.Cast<ComboBoxItem>().ToList().FindIndex(x => x.Tag as string == storedLanguage);
            LanguageBox.SelectedIndex = index >= 0 ? index : 0;
            if (Application.Current is { } app) app.RequestedThemeVariant = _dark ? ThemeVariant.Dark : ThemeVariant.Light;
        }
        catch { }
    }

    private void SavePreferences()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(new { Dark = _dark, Language = _language }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private string T(string value)
    {
        var source = Romanian.FirstOrDefault(x => x.Value == value).Key
            ?? RomanianExtras.FirstOrDefault(x => x.Value == value).Key
            ?? ExtraLanguages.Values.SelectMany(x => x).FirstOrDefault(x => x.Value == value).Key
            ?? value;
        if (_language == "ro") return Romanian.TryGetValue(source, out var translated) ? translated : RomanianExtras.TryGetValue(source, out var extra) ? extra : source;
        if (_language == "en") return source;
        return ExtraLanguages.TryGetValue(_language, out var translations) && translations.TryGetValue(source, out var result) ? result : source;
    }

    private void ApplyLanguageToTree() => ApplyLanguage(this);

    private void ApplyLanguage(Control control)
    {
        if (control is TextBlock text && !string.IsNullOrEmpty(text.Text)) text.Text = T(text.Text);
        if (control is Button button && button.Content is string buttonText) button.Content = T(buttonText);
        if (control is TextBox box && box.Watermark is { } watermark) box.Watermark = T(watermark);
        foreach (var child in ChildrenOf(control)) ApplyLanguage(child);
    }

    private void ApplyThemeToTree()
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = _dark ? ThemeVariant.Dark : ThemeVariant.Light;
        ThemeControl(this);
        ApplySidebarTheme();
        ApplyNavigationStyles();
        ThemeButton.Content = _dark ? "☀️" : "🌙";
    }

    private void ThemeControl(Control control)
    {
        if (control is Window window && window.Background is not null) window.Background = MapBrush(window.Background, false);
        if (control is Panel panel && panel.Background is not null) panel.Background = MapBrush(panel.Background, false);
        if (control is Border border)
        {
            if (border.Background is not null) border.Background = MapBrush(border.Background, false);
            if (border.BorderBrush is not null) border.BorderBrush = MapBrush(border.BorderBrush, false);
        }
        if (control is Button button)
        {
            if (button.Background is not null) button.Background = MapBrush(button.Background, false);
            if (button.Foreground is not null) button.Foreground = MapBrush(button.Foreground, true);
            if (button.BorderBrush is not null) button.BorderBrush = MapBrush(button.BorderBrush, false);
        }
        if (control is TextBlock text && text.Foreground is not null) text.Foreground = MapBrush(text.Foreground, true);
        if (control is TextBox box)
        {
            if (box.Background is not null) box.Background = MapBrush(box.Background, false);
            if (box.Foreground is not null) box.Foreground = MapBrush(box.Foreground, true);
            if (box.BorderBrush is not null) box.BorderBrush = MapBrush(box.BorderBrush, false);
        }
        if (control is ComboBox combo)
        {
            combo.Background = _dark ? Brush("#3A2A20") : Brush("#805437");
            combo.Foreground = Brushes.White;
            combo.BorderBrush = _dark ? Brush("#5A4434") : Brush("#805437");
        }
        if (control is ComboBoxItem item)
        {
            item.Background = _dark ? Brush("#3A2A20") : Brush("#805437");
            item.Foreground = Brushes.White;
        }
        if (control is Ellipse ellipse)
        {
            if (ellipse.Fill is not null) ellipse.Fill = MapBrush(ellipse.Fill, false);
            if (ellipse.Stroke is not null) ellipse.Stroke = MapBrush(ellipse.Stroke, true);
        }
        foreach (var child in ChildrenOf(control)) ThemeControl(child);
    }

    private void ApplyNavigationStyles()
    {
        foreach (var button in Descendants(this).OfType<Button>().Where(x => x.Classes.Contains("nav")))
        {
            if (_wiredNavigation.Add(button))
            {
                button.PointerEntered += (_, _) => { _hoveredNavigation.Add(button); SetNavigationVisual(button); };
                button.PointerExited += (_, _) => { _hoveredNavigation.Remove(button); _pressedNavigation.Remove(button); SetNavigationVisual(button); };
                button.PointerPressed += (_, _) => { _pressedNavigation.Add(button); SetNavigationVisual(button); };
                button.PointerReleased += (_, _) => { _pressedNavigation.Remove(button); SetNavigationVisual(button); };
            }
            SetNavigationVisual(button);
        }
    }

    private void SetNavigationVisual(Button button)
    {
        var selected = button.Tag as string == _currentModule;
        var hovered = _hoveredNavigation.Contains(button);
        var pressed = _pressedNavigation.Contains(button);
        var background = _dark
            ? pressed ? "#4A3628" : hovered || selected ? "#3C2C21" : "#241B15"
            : pressed ? "#E7D7C6" : hovered ? "#F4ECE4" : selected ? "#F0E6DC" : "#FFFFFF";
        button.Background = Brush(background);
        button.Foreground = Brush(_dark ? selected || hovered || pressed ? "#FFFFFF" : "#D0BBA5" : selected || hovered || pressed ? "#70482F" : "#493728");
        button.BorderBrush = Brush(_dark ? selected || hovered || pressed ? "#6A503B" : "#241B15" : selected || hovered || pressed ? "#D8C6B4" : "#FFFFFF");
        button.BorderThickness = new Thickness(selected || hovered || pressed ? 1 : 0);
    }

    private void ApplySidebarTheme()
    {
        Sidebar.Background = Brush(_dark ? "#241B15" : "#FFFFFF");
        Sidebar.BorderBrush = Brush(_dark ? "#241B15" : "#E7EBEF");
        Sidebar.BorderThickness = new Thickness(0, 0, _dark ? 0 : 1, 0);
        BrandWordmark.Foreground = Brush(_dark ? "#FFFFFF" : "#34251A");
        BrandSubtitle.Foreground = Brush(_dark ? "#8190A5" : "#8A7562");
        WorkspaceLabel.Foreground = OperationsLabel.Foreground = Brush(_dark ? "#A7AFC0" : "#8F7663");
        UserName.Foreground = Brush(_dark ? "#FFFFFF" : "#34251A");
        AdminRole.Foreground = Brush(_dark ? "#B3BAC7" : "#8A7562");
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (var child in ChildrenOf(root))
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private IBrush MapBrush(IBrush brush, bool foreground)
    {
        if (brush is not ISolidColorBrush solid) return brush;
        var hex = $"#{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}";
        var pair = foreground ? TextColors : SurfaceColors;
        if (_dark) return pair.TryGetValue(hex, out var dark) ? Brush(dark) : brush;
        var lightEntry = pair.FirstOrDefault(x => x.Value == hex);
        return lightEntry.Key is not null ? Brush(lightEntry.Key) : brush;
    }

    private static readonly Dictionary<string, string> SurfaceColors = new()
    {
        ["#FFFFFF"]="#2C221B", ["#F9F5EF"]="#2C221B", ["#F3EEE7"]="#1F1712", ["#F5F7F8"]="#1F1712", ["#F8F9FA"]="#33271F", ["#E7EBEF"]="#4B392D", ["#EDF0F2"]="#4B392D", ["#EEF1F4"]="#4B392D", ["#E3E8ED"]="#4B392D", ["#D9E0E7"]="#5A4434", ["#E9EFF0"]="#3A2D23", ["#E9F5F0"]="#342D24", ["#EDF2FA"]="#3A2D23", ["#FFF3E8"]="#453324", ["#F2EEFA"]="#423127", ["#F9ECEC"]="#432722", ["#EDF1F6"]="#3A2D23", ["#EEF5F2"]="#342D24", ["#FBF3E9"]="#403126", ["#EFF2F8"]="#3A2D23", ["#805437"]="#A16A43", ["#3A2A20"]="#3A2A20", ["#3C2C21"]="#3C2C21", ["#68452E"]="#D9B18F", ["#8B6A50"]="#C49B79", ["#BB9577"]="#D5B79D", ["#D3BBA9"]="#5A483A", ["#E3D0BC"]="#6A503B"
    };
    private static readonly Dictionary<string, string> TextColors = new()
    {
        ["#18212F"]="#E7EDF4", ["#344054"]="#D3DCE7", ["#68452E"]="#D9B18F", ["#526071"]="#BBC5D2", ["#647083"]="#AEB9C7", ["#687486"]="#AEB9C7", ["#778394"]="#A4B0BF", ["#758194"]="#A4B0BF", ["#8993A1"]="#97A4B4", ["#8B96A5"]="#9CA9B8", ["#9AA3AF"]="#8995A5", ["#68786F"]="#9DAFA7", ["#837665"]="#B8A88F", ["#727B89"]="#A7B2C0", ["#8E9BAE"]="#9EADBE", ["#738198"]="#93A2B5", ["#8190A5"]="#98A8BC", ["#8B6A50"]="#C49B79", ["#AAB5C5"]="#AAB5C5", ["#DEE6EF"]="#DEE6EF", ["#E4EBF3"]="#E4EBF3", ["#FFFFFF"]="#FFFFFF"
    };

    private static IEnumerable<Control> ChildrenOf(Control control)
    {
        if (control is Panel panel) foreach (var child in panel.Children.OfType<Control>()) yield return child;
        if (control is Decorator decorator && decorator.Child is Control decorated) yield return decorated;
        if (control is ContentControl content && content.Content is Control contentChild && !ReferenceEquals(contentChild, control)) yield return contentChild;
        if (control is ItemsControl items) foreach (var item in items.Items.OfType<Control>()) yield return item;
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    private static List<string[]> LoadLocalAuditEvents()
    {
        try { return File.Exists(AuditEventsPath) ? JsonSerializer.Deserialize<List<string[]>>(File.ReadAllText(AuditEventsPath)) ?? [] : []; }
        catch { return []; }
    }

    private static string SafeFile(string value) => string.Concat(value.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-'));

    private static (string Description, string[] Headers, string[][] Rows) ModuleData(string module) => module switch
    {
        "Clients" => ("Manage customer accounts, billing details and account activity.", ["Client", "Type", "Email", "Services", "Since", "Status"], [
            ["Northstar Studio", "Company", "ops@northstar.studio", "8", "Mar 14, 2024", "Active"],
            ["Mara Ionescu", "Individual", "mara.ionescu@mail.ro", "2", "Jun 02, 2024", "Active"],
            ["Atelier Verde SRL", "Company", "office@atelierverde.ro", "4", "Sep 18, 2024", "Active"],
            ["Pixel & Form", "Company", "hello@pixelandform.co", "3", "Jan 21, 2025", "Active"],
            ["Dan Popescu", "Individual", "dan.popescu@mail.ro", "1", "Nov 29, 2026", "Pending"]]),
        "Orders" => ("Review incoming orders and follow them through to service activation.", ["Order", "Client", "Product", "Created", "Total", "Status"], Orders),
        "Services" => ("Monitor provisioned services, renewals and account status.", ["Service", "Client", "Product", "Renewal", "Server", "Status"], [
            ["svc-02841", "Northstar Studio", "VPS Business", "Jan 07, 2027", "ro-buc-02", "Active"], ["svc-02840", "Mara Ionescu", "Web Pro", "Jan 07, 2027", "Shared 01", "Active"], ["svc-02839", "Atelier Verde SRL", "Domain .ro", "Dec 06, 2027", "Registrar", "Active"], ["svc-02838", "Pixel & Form", "VPS Starter", "Dec 22, 2026", "ro-buc-01", "Processing"], ["svc-02821", "Dan Popescu", "Email Business", "Dec 11, 2026", "Mail 02", "Suspended"]]),
        "Billing" => ("Track invoices, balances and recorded customer payments.", ["Invoice", "Client", "Issued", "Due date", "Amount", "Status"], [
            ["INV-2026-1842", "Northstar Studio", "Dec 01, 2026", "Dec 15, 2026", "€148.00", "Unpaid"], ["INV-2026-1841", "Mara Ionescu", "Dec 01, 2026", "Dec 15, 2026", "€21.00", "Paid"], ["INV-2026-1838", "Atelier Verde SRL", "Nov 15, 2026", "Nov 29, 2026", "€96.00", "Overdue"], ["INV-2026-1831", "Pixel & Form", "Nov 01, 2026", "Nov 15, 2026", "€68.00", "Paid"], ["INV-2026-1824", "Dan Popescu", "Oct 15, 2026", "Oct 29, 2026", "€12.00", "Overdue"]]),
        "Support" => ("Triage customer requests and keep each conversation moving.", ["Ticket", "Subject", "Client", "Priority", "Updated", "Status"], [
            ["#TK-3918", "Intermittent VPS network", "Northstar Studio", "High", "12 min ago", "Open"], ["#TK-3917", "Domain transfer status", "Atelier Verde SRL", "Medium", "38 min ago", "In progress"], ["#TK-3916", "Mailbox quota increase", "Mara Ionescu", "Low", "1 hr ago", "Open"], ["#TK-3914", "SSL certificate renewal", "Pixel & Form", "Medium", "2 hrs ago", "In progress"], ["#TK-3911", "Cannot access control panel", "Dan Popescu", "High", "3 hrs ago", "Open"]]),
        "Infrastructure" => ("Review server capacity, availability and hosting providers.", ["Hostname", "Location", "Provider", "CPU", "Storage", "Status"], [
            ["ro-buc-01", "Bucharest · RO", "Hetzner", "42%", "68%", "Healthy"], ["ro-buc-02", "Bucharest · RO", "Hetzner", "58%", "71%", "Healthy"], ["de-fsn-01", "Falkenstein · DE", "Hetzner", "64%", "82%", "At capacity"], ["nl-ams-01", "Amsterdam · NL", "Leaseweb", "38%", "54%", "Healthy"], ["mail-02", "Bucharest · RO", "Eloquence", "29%", "47%", "Healthy"]]),
        "Products" => ("Maintain the hosting catalog, plan details and customer pricing.", ["Product", "Category", "Billing", "Price", "Services", "Status"], [
            ["Web Starter", "Web hosting", "Monthly", "€4.00", "284", "Active"], ["Web Pro", "Web hosting", "Monthly", "€12.00", "412", "Active"], ["VPS Starter", "Virtual server", "Monthly", "€22.00", "168", "Active"], ["VPS Business", "Virtual server", "Monthly", "€48.00", "96", "Active"], ["Email Business", "Email", "Annual", "€36.00", "124", "Active"]]),
        _ => ("A traceable record of important activity across the workspace.", ["Event", "User", "Action", "Entity", "Time", "Status"], [
            ["#AU-72918", "A. Marin", "Invoice marked paid", "INV-2026-1841", "09:42", "Success"], ["#AU-72917", "M. Radu", "Service suspended", "svc-02821", "09:31", "Success"], ["#AU-72916", "A. Marin", "Role updated", "user-0008", "09:18", "Success"], ["#AU-72915", "System", "Payment callback", "INV-2026-1839", "09:12", "Failed"], ["#AU-72914", "I. Pop", "Client record updated", "CL-00482", "08:56", "Success"]])
    };

    private async Task ShowNotice(string title, string message)
    {
        var dialog = new Window { Title = title, Width = 390, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush("#F9F5EF") };
        var close = new Button { Content = "Understood", Classes = { "primary" }, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => dialog.Close();
        dialog.Content = new StackPanel { Margin = new Thickness(24), Spacing = 14, Children = { new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = Brush("#687486"), FontSize = 12 }, close } };
        await dialog.ShowDialog(this);
    }
}




