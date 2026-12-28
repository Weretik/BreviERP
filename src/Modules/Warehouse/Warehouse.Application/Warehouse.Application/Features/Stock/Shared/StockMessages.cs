namespace Warehouse.Application.Features.Stock.Shared;

internal static class StockMessages
{
    public const string CannotMove = "Рух складу записує начальник цеху або адміністратор.";
    public const string LineNotFound = "Рядок складу не знайдено.";
    public const string MovementNotFound = "Рух не знайдено.";
    public const string Stale = "Склад уже змінили. Оновіть сторінку.";
    public const string FabricNotFound = "Тканину не знайдено в «Тканини».";
    public const string FabricWithoutCode = "У тканини немає коду FAB-: додайте його в «Тканини».";
    public const string SupplierNotFound = "Постачальника не знайдено.";
    public const string AlreadyOpened =
        "Ця тканина з таким кольором уже є на складі. Оформіть прихід або «Уточнити».";
    public const string NothingToAdjust = "Фактичний залишок такий самий, як на складі.";
    public const string DeepensShortage =
        "Уточнення не може створити або збільшити від’ємний залишок. Зафіксуйте фактичну витрату.";
    public const string NotHeld = "Тканину з таким кольором на складі не знайдено.";
    public const string OutOfRange = "Метраж перевищує допустимий ліміт.";
    public const string FabricInactive = "Тканина неактивна в «Тканини». Оберіть чинну позицію.";
    public const string IdentityChanged =
        "Характеристики вибраної позиції змінилися в «Тканини». Уточніть тканину перед записом.";
    public const string OperationReused = "Цей номер операції вже використано з іншими даними. Оновіть склад.";
    public const string OperationDate = "Дата операції — реальна дата від 01.01.1900 до 31.12.2100.";
    public const string OperationId = "Оновіть сторінку складу перед збереженням операції.";
    public const string Reason = "Причина — від 3 до 500 символів.";
    public const string CannotReverse = "Цей рух не можна скасувати: видачу на завдання скасовують цілою видачею.";
    public const string AlreadyReversed = "Рух уже скасовано.";
    public const string CannotIssue = "Видає тканину начальник цеху або адміністратор у новому завданні.";
    public const string PlanPartNotFound = "У плані позиції немає такого кольору.";
    public const string IssueNotFound = "Видачу не знайдено.";
    public const string IssueAlreadyReversed = "Видачу вже скасовано.";
    public const string TooMuch = "Забагато метрів.";

    /// <summary>«Не вистачає 2 м: на складі 12 м.» — an issue to an order never spends more than the stock holds.</summary>
    public static string Shortage(decimal missing, decimal held) =>
        $"Не вистачає {Format(missing)} м: на складі {Format(held)} м.";

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("uk-UA"));
    public const string Meters = "Метри — число з двома знаками після коми, більше нуля.";
    public const string Note = "Вкажіть причину.";
    public const string ItemNotFound = "Завдання не знайдено.";
    public const string OrderStale = "Завдання вже змінили. Оновіть сторінку.";
    public const string CannotRevise =
        "Скасування і скасований рух не змінюють.";
    public const string Voided = "Рух скасовано. Спершу скасуйте останню правку, щоб повернути його.";
    public const string RevisionStale = "Рух уже змінили. Оновіть сторінку.";
    public const string NothingToRestore = "Немає правки, яку можна скасувати.";
    public const string RestoreConflict = "Після цієї правки рух уже змінили. Оновіть історію.";
    public const string WrongSign = "Метри не підходять до виду руху: прихід і витрата — більше нуля, початковий залишок — від нуля, уточнення — не нуль.";
    public const string NoTargetChange = "Тканину й колір можна змінити лише в приході або разовій витраті.";
    public const string OrderClosed = "Завдання закрите, скасоване або видалене: тканину на нього не видають.";
    public const string PlanStale = "План позиції вже змінили. Оновіть картку видачі.";
    public const string IssuedQuantity = "Скільки виробів розкроєно — від 1 до кількості позиції.";
    public const string UsedProducts = "Кількість виробів цього списання — ціле число від 1 до кількості позиції.";
    public const string PairStale = "Залишок цієї тканини вже змінився. Оновіть картку видачі.";
    public const string DuplicatePlan = "Плановий компонент указано в іншого кольору цієї тканини.";
    public const string Layer = "Роль тканини: основна, підкладка, утеплювач або фліс.";
    public const string MultiSourceTarget =
        "Цей рядок видачі списано з кількох складських рядків: тканину чи колір у ньому не змінюють. Скасуйте видачу і видайте наново.";
    public const string NothingToRefresh = "Норма не змінилася: план той самий.";
    public const string NotIssuedToItem = "Цієї тканини в цьому кольорі на позицію не видавали: повертати нічого.";
    public const string CannotReturn = "Повертати тканину на склад може начальник цеху або адміністратор.";

    public static string ReturnTooMuch(decimal left) =>
        $"Повернути можна не більше, ніж видано на позицію і ще не повернено: {Format(left)} м.";

    public const string CannotImport = "Переносити склад може лише адміністратор.";
}
