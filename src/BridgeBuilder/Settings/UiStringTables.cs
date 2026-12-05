namespace BridgeBuilder.Settings;

/// <summary>
/// The shipped base translations, one factory per locale in this file.
/// Every table sets exactly the same keys.
/// </summary>
internal static partial class UiStringTables
{
    internal static UiStrings English() => new UiStrings
    {
        TabOptions = "Options",
        GroupStatus = "Status",
        GroupActions = "Actions",
        GroupExport = "Export",
        GroupMaintenance = "Maintenance",


        StateNoWorld = "Load a city or the Editor to use Bridge Builder.",
        StateGameplayBlocked = "Bridge generation outside the Editor is disabled. Enable it in the settings or open the Editor.",
        StatePageIndicator = "Page {0} of {1} - showing {2}-{3} of {4}.",
        StateReady = "{0} roads: {1} exported, {2} not exported, {3} changed since export.",
        StateSelected = "{0} ticked.",
        StateRestartHint = "Generated bridges are registered immediately; no restart needed.",
        OperationSummary = "Last operation: {0} generated, {1} removed, {2} skipped, {3} failed.",
    };

    internal static UiStrings SimplifiedChinese() => new UiStrings
    {
        TabOptions = "选项",
        GroupStatus = "状态",
        GroupActions = "操作",
        GroupExport = "导出",
        GroupMaintenance = "维护",


        StateNoWorld = "请载入城市或编辑器以使用桥梁建造者。",
        StateGameplayBlocked = "已禁止在编辑器外生成桥梁。请在设置中启用，或打开编辑器。",
        StatePageIndicator = "第 {0}/{1} 页——显示第 {2}–{3} 条，共 {4} 条。",
        StateReady = "共 {0} 条道路：{1} 条已导出，{2} 条未导出，{3} 条有变动。",
        StateSelected = "已勾选 {0} 条。",
        StateRestartHint = "生成的桥梁会立即注册，无需重启。",
        OperationSummary = "上次操作：生成 {0}，移除 {1}，跳过 {2}，失败 {3}。",
    };

    internal static UiStrings TraditionalChinese() => new UiStrings
    {
        TabOptions = "選項",
        GroupStatus = "狀態",
        GroupActions = "操作",
        GroupExport = "匯出",
        GroupMaintenance = "維護",


        StateNoWorld = "請載入城市或編輯器以使用橋梁建造者。",
        StateGameplayBlocked = "已禁止在編輯器外產生橋梁。請在設定中啟用，或開啟編輯器。",
        StatePageIndicator = "第 {0}/{1} 頁——顯示第 {2}–{3} 條，共 {4} 條。",
        StateReady = "共 {0} 條道路：{1} 條已匯出，{2} 條未匯出，{3} 條有變動。",
        StateSelected = "已勾選 {0} 條。",
        StateRestartHint = "產生的橋梁會立即註冊，無需重新啟動。",
        OperationSummary = "上次操作：產生 {0}，移除 {1}，略過 {2}，失敗 {3}。",
    };

    internal static UiStrings Japanese() => new UiStrings
    {
        TabOptions = "設定",
        GroupStatus = "状態",
        GroupActions = "操作",
        GroupExport = "エクスポート",
        GroupMaintenance = "メンテナンス",


        StateNoWorld = "Bridge Builder を使うには都市またはエディターを読み込んでください。",
        StateGameplayBlocked = "エディター外での橋の生成は無効です。設定で有効にするか、エディターを開いてください。",
        StatePageIndicator = "{1} ページ中 {0} ページ目 - {4} 件中 {2}-{3} 件を表示。",
        StateReady = "道路 {0} 件: エクスポート済み {1}、未エクスポート {2}、変更あり {3}。",
        StateSelected = "{0} 件を選択中。",
        StateRestartHint = "生成した橋はすぐに登録されます。再起動は不要です。",
        OperationSummary = "前回の操作：生成 {0}、削除 {1}、スキップ {2}、失敗 {3}。",
    };

    internal static UiStrings Korean() => new UiStrings
    {
        TabOptions = "설정",
        GroupStatus = "상태",
        GroupActions = "작업",
        GroupExport = "내보내기",
        GroupMaintenance = "관리",


        StateNoWorld = "Bridge Builder를 사용하려면 도시 또는 편집기를 불러오세요.",
        StateGameplayBlocked = "편집기 밖에서 다리 생성이 비활성화되어 있습니다. 설정에서 활성화하거나 편집기를 여세요.",
        StatePageIndicator = "{1}페이지 중 {0}페이지 - 전체 {4}개 중 {2}-{3}개 표시.",
        StateReady = "도로 {0}개: 내보냄 {1}, 안 함 {2}, 변경됨 {3}.",
        StateSelected = "{0}개 선택됨.",
        StateRestartHint = "생성된 다리는 즉시 등록됩니다. 재시작할 필요가 없습니다.",
        OperationSummary = "마지막 작업: 생성 {0}, 제거 {1}, 건너뜀 {2}, 실패 {3}.",
    };

    internal static UiStrings German() => new UiStrings
    {
        TabOptions = "Optionen",
        GroupStatus = "Status",
        GroupActions = "Aktionen",
        GroupExport = "Export",
        GroupMaintenance = "Wartung",


        StateNoWorld = "Lade eine Stadt oder den Editor, um Bridge Builder zu verwenden.",
        StateGameplayBlocked = "Die Brückenerstellung außerhalb des Editors ist deaktiviert. Aktiviere sie in den Einstellungen oder öffne den Editor.",
        StatePageIndicator = "Seite {0} von {1} - zeigt {2}-{3} von {4}.",
        StateReady = "{0} Straßen: {1} exportiert, {2} nicht exportiert, {3} seit dem Export geändert.",
        StateSelected = "{0} ausgewählt.",
        StateRestartHint = "Erstellte Brücken werden sofort registriert; kein Neustart erforderlich.",
        OperationSummary = "Letzter Vorgang: {0} erstellt, {1} entfernt, {2} übersprungen, {3} fehlgeschlagen.",
    };

    internal static UiStrings French() => new UiStrings
    {
        TabOptions = "Options",
        GroupStatus = "État",
        GroupActions = "Actions",
        GroupExport = "Export",
        GroupMaintenance = "Maintenance",


        StateNoWorld = "Chargez une ville ou l’éditeur pour utiliser Bridge Builder.",
        StateGameplayBlocked = "La création de ponts hors de l’éditeur est désactivée. Activez-la dans les paramètres ou ouvrez l’éditeur.",
        StatePageIndicator = "Page {0} sur {1} - {2}-{3} sur {4} affichées.",
        StateReady = "{0} routes : {1} exportées, {2} non exportées, {3} modifiées depuis l'export.",
        StateSelected = "{0} cochée(s).",
        StateRestartHint = "Les ponts créés sont enregistrés immédiatement ; aucun redémarrage nécessaire.",
        OperationSummary = "Dernière opération : {0} créés, {1} supprimés, {2} ignorés, {3} échecs.",
    };

    internal static UiStrings Spanish() => new UiStrings
    {
        TabOptions = "Opciones",
        GroupStatus = "Estado",
        GroupActions = "Acciones",
        GroupExport = "Exportación",
        GroupMaintenance = "Mantenimiento",


        StateNoWorld = "Carga una ciudad o el editor para usar Bridge Builder.",
        StateGameplayBlocked = "La generación de puentes fuera del editor está desactivada. Actívala en los ajustes o abre el editor.",
        StatePageIndicator = "Página {0} de {1}: mostrando {2}-{3} de {4}.",
        StateReady = "{0} carreteras: {1} exportadas, {2} sin exportar, {3} modificadas desde la exportación.",
        StateSelected = "{0} marcadas.",
        StateRestartHint = "Los puentes generados se registran inmediatamente; no es necesario reiniciar.",
        OperationSummary = "Última operación: {0} generados, {1} eliminados, {2} omitidos, {3} fallidos.",
    };

    internal static UiStrings Italian() => new UiStrings
    {
        TabOptions = "Opzioni",
        GroupStatus = "Stato",
        GroupActions = "Azioni",
        GroupExport = "Esportazione",
        GroupMaintenance = "Manutenzione",


        StateNoWorld = "Carica una città o l’editor per usare Bridge Builder.",
        StateGameplayBlocked = "La generazione di ponti fuori dall’editor è disattivata. Attivala nelle impostazioni o apri l’editor.",
        StatePageIndicator = "Pagina {0} di {1} - mostra {2}-{3} di {4}.",
        StateReady = "{0} strade: {1} esportate, {2} non esportate, {3} modificate dall'esportazione.",
        StateSelected = "{0} selezionate.",
        StateRestartHint = "I ponti generati vengono registrati subito; non occorre riavviare.",
        OperationSummary = "Ultima operazione: {0} generati, {1} rimossi, {2} ignorati, {3} non riusciti.",
    };

    internal static UiStrings Polish() => new UiStrings
    {
        TabOptions = "Opcje",
        GroupStatus = "Stan",
        GroupActions = "Akcje",
        GroupExport = "Eksport",
        GroupMaintenance = "Konserwacja",


        StateNoWorld = "Wczytaj miasto lub edytor, aby używać Bridge Builder.",
        StateGameplayBlocked = "Generowanie mostów poza edytorem jest wyłączone. Włącz je w ustawieniach lub otwórz edytor.",
        StatePageIndicator = "Strona {0} z {1} - pokazano {2}-{3} z {4}.",
        StateReady = "Dróg: {0} - wyeksportowane: {1}, niewyeksportowane: {2}, zmienione: {3}.",
        StateSelected = "Zaznaczono: {0}.",
        StateRestartHint = "Wygenerowane mosty są rejestrowane od razu; ponowne uruchomienie nie jest wymagane.",
        OperationSummary = "Ostatnia operacja: {0} wygenerowano, {1} usunięto, {2} pominięto, {3} błędy.",
    };

    internal static UiStrings Portuguese() => new UiStrings
    {
        TabOptions = "Opções",
        GroupStatus = "Estado",
        GroupActions = "Ações",
        GroupExport = "Exportação",
        GroupMaintenance = "Manutenção",


        StateNoWorld = "Carregue uma cidade ou o editor para usar o Bridge Builder.",
        StateGameplayBlocked = "A geração de pontes fora do editor está desativada. Ative-a nas configurações ou abra o editor.",
        StatePageIndicator = "Página {0} de {1} - a mostrar {2}-{3} de {4}.",
        StateReady = "{0} estradas: {1} exportadas, {2} não exportadas, {3} alteradas desde a exportação.",
        StateSelected = "{0} marcadas.",
        StateRestartHint = "As pontes geradas são registradas imediatamente; não é necessário reiniciar.",
        OperationSummary = "Última operação: {0} geradas, {1} removidas, {2} ignoradas, {3} falhas.",
    };

    internal static UiStrings Russian() => new UiStrings
    {
        TabOptions = "Параметры",
        GroupStatus = "Состояние",
        GroupActions = "Действия",
        GroupExport = "Экспорт",
        GroupMaintenance = "Обслуживание",


        StateNoWorld = "Загрузите город или редактор, чтобы использовать Bridge Builder.",
        StateGameplayBlocked = "Создание мостов вне редактора отключено. Включите его в настройках или откройте редактор.",
        StatePageIndicator = "Страница {0} из {1} - показаны {2}-{3} из {4}.",
        StateReady = "Дорог: {0} - экспортировано {1}, не экспортировано {2}, изменено {3}.",
        StateSelected = "Отмечено: {0}.",
        StateRestartHint = "Созданные мосты регистрируются сразу; перезапуск не требуется.",
        OperationSummary = "Последняя операция: создано {0}, удалено {1}, пропущено {2}, ошибок {3}.",
    };
}
