using System;
using System.Collections.Generic;
using System.Globalization;

namespace BridgeBuilder.Settings;

/// <summary>Shared runtime UI translations. Never use translated text as an asset identifier.</summary>
internal static class RuntimeUiText
{
    // Column order is explicit and checked by tools/CheckRuntimeLocalization.mjs.
    internal static readonly string[] LocaleIds =
    {
        "en-US", "zh-HANS", "zh-HANT", "de-DE", "es-ES", "fr-FR",
        "it-IT", "ja-JP", "ko-KR", "pl-PL", "pt-BR", "ru-RU"
    };

    private static readonly Dictionary<string, string[]> Entries = new(StringComparer.Ordinal)
    {
        ["UpdateNoticeTitle"] = new[]
        {
            "What’s new",
            "更新内容",
            "更新內容",
            "Neuerungen",
            "Novedades",
            "Nouveautés",
            "Novità",
            "更新情報",
            "업데이트 소식",
            "Nowości",
            "Novidades",
            "Что нового"
        },
        ["UpdateBxpHeading"] = new[]
        {
            "Bridge Expansion Pack migration",
            "Bridge Expansion Pack 迁移提醒",
            "Bridge Expansion Pack 移轉提醒",
            "Wechsel von Bridge Expansion Pack",
            "Migración de Bridge Expansion Pack",
            "Migration de Bridge Expansion Pack",
            "Migrazione da Bridge Expansion Pack",
            "Bridge Expansion Pack の移行について",
            "Bridge Expansion Pack 이전 안내",
            "Migracja z Bridge Expansion Pack",
            "Migração do Bridge Expansion Pack",
            "Переход с Bridge Expansion Pack"
        },
        ["UpdateBxpText"] = new[]
        {
            "If you still use Bridge Expansion Pack, please switch to Bridge Expansion Pack Updated. The original pack is still supported. Some bridge styles require DLC.",
            "如果你仍在使用 Bridge Expansion Pack，请切换到新版 Bridge Expansion Pack Updated。旧版目前仍受支持，部分桥型仍需相应的 DLC。",
            "如果你仍在使用 Bridge Expansion Pack，請切換至新版 Bridge Expansion Pack Updated。舊版目前仍受支援，部分橋型仍需相應的 DLC。",
            "Falls du noch Bridge Expansion Pack verwendest, wechsle bitte zu Bridge Expansion Pack Updated. Die alte Version wird weiterhin unterstützt. Manche Brückentypen erfordern DLCs.",
            "Si aún usas Bridge Expansion Pack, cambia a Bridge Expansion Pack Updated. La versión original sigue siendo compatible. Algunos estilos requieren DLC.",
            "Si vous utilisez encore Bridge Expansion Pack, passez à Bridge Expansion Pack Updated. La version d’origine reste compatible. Certains styles nécessitent des DLC.",
            "Se usi ancora Bridge Expansion Pack, passa a Bridge Expansion Pack Updated. La versione originale è ancora supportata. Alcuni stili richiedono dei DLC.",
            "Bridge Expansion Pack をお使いの方は、Bridge Expansion Pack Updated に移行してください。旧版も引き続き利用できます。一部の橋には別途 DLC が必要です。",
            "아직 Bridge Expansion Pack을 사용 중이라면 Bridge Expansion Pack Updated로 전환해 주세요. 기존 버전도 계속 지원하며 일부 교량에는 DLC가 필요합니다.",
            "Jeśli nadal używasz Bridge Expansion Pack, przejdź na Bridge Expansion Pack Updated. Pierwotna wersja jest nadal obsługiwana. Niektóre style wymagają DLC.",
            "Se ainda usa o Bridge Expansion Pack, mude para o Bridge Expansion Pack Updated. A versão original continua compatível. Alguns estilos exigem DLC.",
            "Если вы всё ещё используете Bridge Expansion Pack, перейдите на Bridge Expansion Pack Updated. Исходная версия по-прежнему поддерживается. Для некоторых стилей нужны DLC."
        },
        ["UpdateWaterfrontHeading"] = new[]
        {
            "Piers, quays and dams",
            "码头、埠头与水坝",
            "碼頭、碼頭區與水壩",
            "Piers, Kais und Staudämme",
            "Muelles, atracaderos y presas",
            "Jetées, quais et barrages",
            "Moli, banchine e dighe",
            "埠頭・岸壁・ダム",
            "부두, 방파제 및 댐",
            "Mola, keje i zapory",
            "Píeres, cais e barragens",
            "Причалы, набережные и плотины"
        },
        ["UpdateWaterfrontText"] = new[]
        {
            "Bridge Builder can now generate piers, quays and dams. Filter bridge styles by “{0}”, “{1}” or “{2}”.",
            "Bridge Builder 现已支持生成{0}、{1}和{2}。可在桥型列表中按类别筛选。",
            "Bridge Builder 現已支援生成{0}、{1}和{2}。可在橋型清單中依類別篩選。",
            "Mit Bridge Builder kannst du jetzt {0}, {1} und {2} erstellen. Filtere die Brückentypen nach Kategorie.",
            "Bridge Builder ya permite crear muelles, atracaderos y presas. Filtra los estilos de puente por «{0}», «{1}» o «{2}».",
            "Bridge Builder permet désormais de créer des jetées, des quais et des barrages. Filtrez les styles de pont par « {0} », « {1} » ou « {2} ».",
            "Con Bridge Builder ora puoi creare moli, banchine e dighe. Filtra gli stili di ponte per «{0}», «{1}» o «{2}».",
            "Bridge Builder で{0}・{1}・{2}を生成できるようになりました。橋の一覧で種類を絞り込めます。",
            "이제 Bridge Builder에서 {0}, {1}, {2}을 생성할 수 있습니다. 교량 목록에서 유형별로 필터링하세요.",
            "W Bridge Builder możesz teraz tworzyć mola, keje i zapory. Filtruj style mostów według kategorii „{0}”, „{1}” lub „{2}”.",
            "Agora o Bridge Builder permite criar píeres, cais e barragens. Filtre os estilos de ponte por “{0}”, “{1}” ou “{2}”.",
            "Теперь Bridge Builder создаёт объекты из категорий «{0}», «{1}» и «{2}»."
        },
        ["UpdatePreviewHeading"] = new[]
        {
            "Bridge preview",
            "桥梁预览",
            "橋梁預覽",
            "Brückenvorschau",
            "Vista previa del puente",
            "Aperçu du pont",
            "Anteprima del ponte",
            "橋のプレビュー",
            "교량 미리보기",
            "Podgląd mostu",
            "Prévia da ponte",
            "Предпросмотр моста"
        },
        ["UpdatePreviewText"] = new[]
        {
            "Click the bridge preview to inspect the deck, piers and attachments up close. Drag with the middle mouse button to rotate. Use the arrow keys to pan or click the cube in the upper right to change views.",
            "点击桥梁预览图，放大查看桥面、桥墩和附属设施。按住鼠标中键拖动可旋转视角，方向键可平移。点击右上角的导航立方体可快速切换视角。",
            "點選橋梁預覽圖，放大查看橋面、橋墩和附屬設施。按住滑鼠中鍵拖曳可旋轉視角，方向鍵可平移。點選右上角的導覽立方體可快速切換視角。",
            "Klicke auf die Brückenvorschau, um Fahrbahn, Pfeiler und Anbauten zu vergrößern. Ziehe mit der mittleren Maustaste zum Drehen. Verschiebe die Ansicht mit den Pfeiltasten oder wechsle sie mit dem Würfel oben rechts.",
            "Haz clic en la vista previa para ver de cerca el tablero, las pilas y los accesorios. Arrastra con el botón central para girar. Usa las flechas para desplazar la vista o el cubo superior derecho para cambiar de ángulo.",
            "Cliquez sur l’aperçu pour voir le tablier, les piles et les équipements de près. Faites glisser avec le bouton central pour pivoter. Utilisez les flèches pour déplacer la vue ou le cube en haut à droite pour changer d’angle.",
            "Fai clic sull’anteprima per osservare da vicino impalcato, pile e accessori. Trascina con il pulsante centrale per ruotare. Usa le frecce per spostare la vista o il cubo in alto a destra per cambiare angolazione.",
            "橋のプレビューをクリックすると、橋面や橋脚、付属設備を拡大表示できます。マウスの中ボタンを押しながらドラッグで回転、矢印キーで平行移動できます。右上のキューブをクリックすると視点が切り替わります。",
            "다리 미리보기를 클릭하면 상판, 교각, 부속 시설을 확대해 볼 수 있습니다. 마우스 가운데 버튼을 누른 채 드래그하면 회전하고 방향키로 이동합니다. 오른쪽 위 큐브를 클릭하면 시점이 바뀝니다.",
            "Kliknij podgląd mostu, aby obejrzeć z bliska pomost, filary i wyposażenie. Przeciągnij środkowym przyciskiem myszy, aby obrócić widok. Przesuwaj go strzałkami lub zmień kąt za pomocą sześcianu w prawym górnym rogu.",
            "Clique na prévia da ponte para ver o tabuleiro, os pilares e os acessórios de perto. Arraste com o botão central para girar. Use as setas para mover a vista ou o cubo no canto superior direito para mudar o ângulo.",
            "Нажмите на изображение моста, чтобы рассмотреть полотно, опоры и оборудование. Перетаскивайте мышь с зажатой средней кнопкой для поворота. Перемещайте вид стрелками или выберите ракурс на кубе справа вверху."
        },
        ["CreationFileWarning"] = new[]
        {
            "A file could not be read or saved during bridge creation. Check disk space and permissions.\n{0}",
            "创建桥梁时无法读取或保存文件。请检查磁盘空间和读写权限。\n{0}",
            "建立橋梁時無法讀取或儲存檔案。請檢查磁碟空間和讀寫權限。\n{0}",
            "Beim Erstellen der Brücke konnte eine Datei nicht gelesen oder gespeichert werden. Speicherplatz und Rechte prüfen.\n{0}",
            "No se pudo leer o guardar un archivo al crear el puente. Comprueba el espacio y los permisos.\n{0}",
            "Lecture ou écriture impossible lors de la création du pont. Vérifiez l’espace disque et les autorisations.\n{0}",
            "Impossibile leggere o salvare un file durante la creazione del ponte. Controlla lo spazio e i permessi.\n{0}",
            "橋の作成中にファイルを読み込むか保存することができませんでした。空き容量とアクセス権を確認してください。\n{0}",
            "다리 생성 중 파일을 읽거나 저장할 수 없습니다. 디스크 공간과 권한을 확인하세요.\n{0}",
            "Nie udało się odczytać lub zapisać pliku podczas tworzenia mostu. Sprawdź miejsce i uprawnienia.\n{0}",
            "Falha ao ler ou salvar um arquivo ao criar a ponte. Verifique o espaço e as permissões.\n{0}",
            "Не удалось прочитать или сохранить файл при создании моста. Проверьте место на диске и права доступа.\n{0}"
        },
        ["BatchSelect"] = new[]
        {
            "Multi-select", "批量选择", "批次選取", "Mehrfachauswahl", "Selección múltiple", "Sélection multiple", "Selezione multipla", "複数選択", "다중 선택", "Wybór wielu", "Seleção múltipla", "Множественный выбор"
        },
        ["BatchCount"] = new[]
        {
            "{0} selected", "已选 {0} 座", "已選 {0} 座", "{0} ausgewählt", "Selección ({0})", "Sélection ({0})", "Selezione ({0})", "{0} 件選択中", "{0}개 선택됨", "Wybrano {0}", "Seleção ({0})", "Выбрано {0}"
        },
        ["BatchExport"] = new[]
        {
            "Export selected", "批量导出", "批次匯出", "Auswahl exportieren", "Exportar selección", "Exporter la sélection", "Esporta selezione", "一括エクスポート", "일괄 내보내기", "Eksportuj wybrane", "Exportar seleção", "Экспорт выбранных"
        },
        ["BatchDelete"] = new[]
        {
            "Delete selected", "批量删除", "批次刪除", "Auswahl löschen", "Eliminar selección", "Supprimer la sélection", "Elimina selezione", "一括削除", "일괄 삭제", "Usuń wybrane", "Excluir seleção", "Удалить выбранные"
        },
        ["DeleteSelectionBusy"] = new[]
        {
            "The game is busy. Please confirm deletion of the selected bridges again later. No bridges were deleted.",
            "当前游戏正忙，请稍后重新确认批量删除。本次未删除桥梁。",
            "目前遊戲忙碌中，請稍後重新確認批次刪除。本次未刪除任何橋梁。",
            "Das Spiel ist gerade beschäftigt. Bestätige das Löschen der ausgewählten Brücken später erneut. Es wurden keine Brücken gelöscht.",
            "El juego está ocupado. Vuelve a confirmar la eliminación de los puentes seleccionados más tarde. No se ha eliminado ningún puente.",
            "Le jeu est occupé. Veuillez confirmer à nouveau la suppression des ponts sélectionnés ultérieurement. Aucun pont n’a été supprimé.",
            "Il gioco è occupato. Conferma di nuovo l’eliminazione dei ponti selezionati più tardi. Nessun ponte è stato eliminato.",
            "ゲームが処理中です。しばらくしてから、選択した橋の一括削除をもう一度確定してください。今回は橋を削除していません。",
            "게임이 다른 작업을 처리 중입니다. 잠시 후 선택한 교량의 일괄 삭제를 다시 확인하세요. 이번에는 교량이 삭제되지 않았습니다.",
            "Gra jest teraz zajęta. Potwierdź ponownie usunięcie wybranych mostów za chwilę. Nie usunięto żadnego mostu.",
            "O jogo está ocupado. Confirme novamente a exclusão das pontes selecionadas mais tarde. Nenhuma ponte foi excluída.",
            "Игра сейчас занята. Позже ещё раз подтвердите удаление выбранных мостов. Ни один мост не был удалён."
        },
        ["ConfirmBatchDelete"] = new[]
        {
            "Permanently delete the selected bridges ({0}) and their placed instances and attached pillars on this map? This cannot be undone. Other saves may lose these bridges.",
            "确定永久删除选中的 {0} 座桥梁吗？当前地图上这些桥梁的所有实例及其附属桥墩也将被移除。此操作无法撤销，其他存档可能缺失这些桥梁。",
            "確定永久刪除選取的 {0} 座橋梁嗎？目前地圖上的所有對應實例及附屬橋墩也會移除。此操作無法復原，其他存檔可能缺少這些橋梁。",
            "Ausgewählte Brücken ({0}) samt allen Exemplaren und zugehörigen Pfeilern auf dieser Karte endgültig löschen? Dies lässt sich nicht rückgängig machen. In anderen Spielständen können diese Brücken fehlen.",
            "¿Eliminar los puentes seleccionados ({0}), todas sus instancias y sus pilares en este mapa? No se puede deshacer. Pueden faltar en otras partidas.",
            "Supprimer les ponts sélectionnés ({0}), tous leurs exemplaires et leurs piles sur cette carte ? Cette action est irréversible. Ces ponts pourraient manquer dans d’autres sauvegardes.",
            "Eliminare i ponti selezionati ({0}), tutte le loro istanze e i relativi piloni sulla mappa? Operazione irreversibile. I ponti potrebbero mancare in altri salvataggi.",
            "選択した橋（{0} 件）と、このマップに配置されたすべての対象の橋および付属の橋脚を削除しますか？元に戻せません。他のセーブデータでこれらの橋が失われる場合があります。",
            "선택한 교량 {0}개와 현재 지도에 배치된 해당 교량 및 부속 교각을 모두 삭제할까요? 되돌릴 수 없으며 다른 저장 파일에서 해당 교량이 사라질 수 있습니다.",
            "Usunąć wybrane mosty ({0}), wszystkie ich wystąpienia i powiązane filary na tej mapie? Tej operacji nie można cofnąć. W innych zapisach gry może brakować tych mostów.",
            "Excluir as pontes selecionadas ({0}), todas as suas instâncias e os respectivos pilares neste mapa? A ação é irreversível. Essas pontes podem faltar em outros jogos salvos.",
            "Удалить выбранные мосты ({0}), все их экземпляры и связанные с ними опоры на этой карте? Действие необратимо. В других сохранениях эти мосты могут исчезнуть."
        },
        ["AppearanceFailed"] = new[]
        {
            "Could not save bridge colors. See the BridgeBuilder log.", "无法保存桥梁颜色。请查看 BridgeBuilder 日志。", "無法儲存橋梁顏色。請查看 BridgeBuilder 記錄。", "Brückenfarben konnten nicht gespeichert werden. Siehe BridgeBuilder-Protokoll.", "No se pudieron guardar los colores del puente. Consulta el registro de BridgeBuilder.", "Impossible d’enregistrer les couleurs du pont. Consultez le journal BridgeBuilder.", "Impossibile salvare i colori del ponte. Consulta il registro di BridgeBuilder.", "橋の色を保存できませんでした。BridgeBuilder のログを確認してください。", "교량 색상을 저장하지 못했습니다. BridgeBuilder 로그를 확인하세요.", "Nie można zapisać kolorów mostu. Sprawdź dziennik BridgeBuilder.", "Não foi possível salvar as cores da ponte. Consulte o registro do BridgeBuilder.", "Не удалось сохранить цвета моста. См. журнал BridgeBuilder."
        },
        ["BrowseDirectory"] = new[]
        {
            "Choose folder…", "选择目录…", "選擇目錄…", "Ordner auswählen…", "Elegir carpeta…", "Choisir un dossier…", "Scegli cartella…", "フォルダーを選択…", "폴더 선택…", "Wybierz folder…", "Escolher pasta…", "Выбрать папку…"
        },
        ["OpenExportDirectory"] = new[]
        {
            "Open folder", "打开目录", "開啟目錄", "Ordner öffnen", "Abrir carpeta", "Ouvrir le dossier", "Apri cartella", "フォルダーを開く", "폴더 열기", "Otwórz folder", "Abrir pasta", "Открыть папку"
        },
        ["OpenExportDirectoryFailed"] = new[]
        {
            "The bridge was exported, but its folder could not be opened.", "桥梁已导出，但无法打开所在目录。", "橋梁已匯出，但無法開啟所在目錄。", "Die Brücke wurde exportiert, aber der Ordner konnte nicht geöffnet werden.", "El puente se exportó, pero no se pudo abrir su carpeta.", "Le pont a été exporté, mais son dossier n’a pas pu être ouvert.", "Il ponte è stato esportato, ma non è stato possibile aprire la cartella.", "橋はエクスポートされましたが、フォルダーを開けませんでした。", "교량은 내보냈지만 폴더를 열 수 없습니다.", "Most wyeksportowano, ale nie można otworzyć folderu.", "A ponte foi exportada, mas não foi possível abrir a pasta.", "Мост экспортирован, но открыть папку не удалось."
        },
        ["Export"] = new[]
        {
            "Export", "导出", "匯出", "Exportieren", "Exportar", "Exporter", "Esporta", "エクスポート", "내보내기", "Eksportuj", "Exportar", "Экспорт"
        },
        ["ExportTab"] = new[]
        {
            "Export bridge", "导出桥梁", "匯出橋梁", "Brücke exportieren", "Exportar puente", "Exporter le pont", "Esporta ponte", "橋をエクスポート", "교량 내보내기", "Eksportuj most", "Exportar ponte", "Экспорт моста"
        },
        ["ExportFolder"] = new[]
        {
            "Top-level folder name", "一级目录名称", "第一層目錄名稱", "Name des obersten Ordners", "Nombre de la carpeta principal", "Nom du dossier racine", "Nome della cartella principale", "最上位フォルダー名", "최상위 폴더 이름", "Nazwa folderu głównego", "Nome da pasta principal", "Имя корневой папки"
        },
        ["ExportFolderInvalid"] = new[]
        {
            "Enter a folder name of 1–255 characters. Do not use control characters, < > : \" / \\ | ? *, reserved device names, or a trailing space or period.", "请输入 1–255 个字符的目录名称。不能包含控制字符、< > : \" / \\ | ? *，不能使用系统保留设备名，也不能以空格或句点结尾。", "請輸入 1–255 個字元的目錄名稱。不得包含控制字元、< > : \" / \\ | ? *，不得使用系統保留裝置名稱，也不得以空格或句點結尾。", "Geben Sie einen Ordnernamen mit 1–255 Zeichen ein. Keine Steuerzeichen, < > : \" / \\ | ? *, reservierten Gerätenamen oder Leerzeichen/Punkte am Ende.", "Introduce un nombre de 1–255 caracteres. No uses caracteres de control, < > : \" / \\ | ? *, nombres de dispositivo reservados ni espacios o puntos al final.", "Saisissez un nom de 1 à 255 caractères, sans caractères de contrôle, < > : \" / \\ | ? *, noms de périphériques réservés, ni espace ou point final.", "Inserisci un nome di 1–255 caratteri. Non usare caratteri di controllo, < > : \" / \\ | ? *, nomi di dispositivi riservati o spazi e punti finali.", "1～255 文字のフォルダー名を入力してください。制御文字、< > : \" / \\ | ? *、予約済みデバイス名、末尾の空白やピリオドは使用できません。", "1–255자의 폴더 이름을 입력하세요. 제어 문자, < > : \" / \\ | ? *, 예약된 장치 이름, 끝의 공백이나 마침표는 사용할 수 없습니다.", "Wpisz nazwę folderu o długości 1–255 znaków. Bez znaków sterujących, < > : \" / \\ | ? *, zastrzeżonych nazw urządzeń oraz spacji lub kropki na końcu.", "Insira um nome de 1–255 caracteres. Não use caracteres de controle, < > : \" / \\ | ? *, nomes de dispositivos reservados nem espaço ou ponto no final.", "Введите имя папки длиной 1–255 символов. Нельзя использовать управляющие символы, < > : \" / \\ | ? *, зарезервированные имена устройств, пробел или точку в конце."
        },
        ["ExportPath"] = new[]
        {
            "Save location and filename", "保存位置和文件名", "儲存位置與檔名", "Speicherort und Dateiname", "Ubicación y nombre del archivo", "Emplacement et nom du fichier", "Percorso e nome del file", "保存先とファイル名", "저장 위치 및 파일 이름", "Lokalizacja i nazwa pliku", "Local e nome do arquivo", "Путь и имя файла"
        },
        ["ExportBusy"] = new[]
        {
            "Exporting…", "正在导出…", "正在匯出…", "Export läuft…", "Exportando…", "Exportation…", "Esportazione…", "エクスポート中…", "내보내는 중…", "Eksportowanie…", "Exportando…", "Экспорт…"
        },
        ["ExportDirectory"] = new[]
        {
            "Default export directory", "默认导出目录", "預設匯出目錄", "Standard-Exportordner", "Carpeta de exportación predeterminada", "Dossier d’exportation par défaut", "Cartella di esportazione predefinita", "既定のエクスポート先", "기본 내보내기 폴더", "Domyślny folder eksportu", "Pasta padrão de exportação", "Папка экспорта по умолчанию"
        },
        ["ExportDirectoryDescription"] = new[]
        {
            "Default folder for bridge ZIP files. Confirm or change the path and filename before exporting.", "桥梁 ZIP 的默认保存目录。导出前可确认或更改路径和文件名。", "橋梁 ZIP 的預設儲存目錄。匯出前可確認或更改路徑與檔名。", "Standardordner für Brücken-ZIP-Dateien. Pfad und Dateiname vor dem Export bestätigen oder ändern.", "Carpeta predeterminada para ZIP de puentes. Confirma o cambia la ruta y el nombre antes de exportar.", "Dossier par défaut des ZIP de ponts. Confirmez ou modifiez le chemin et le nom avant l’exportation.", "Cartella predefinita per gli ZIP dei ponti. Conferma o modifica percorso e nome prima di esportare.", "橋の ZIP の既定フォルダー。エクスポート前にパスとファイル名を確認・変更できます。", "교량 ZIP의 기본 폴더입니다. 내보내기 전에 경로와 파일 이름을 확인하거나 변경하세요.", "Domyślny folder plików ZIP mostów. Przed eksportem potwierdź lub zmień ścieżkę i nazwę.", "Pasta padrão dos ZIPs de pontes. Confirme ou altere o caminho e o nome antes de exportar.", "Папка ZIP-файлов мостов. Перед экспортом подтвердите или измените путь и имя."
        },
        ["ExportSuccess"] = new[]
        {
            "Bridge exported to:\n{0}", "桥梁已导出至：\n{0}", "橋梁已匯出至：\n{0}", "Brücke exportiert nach:\n{0}", "Puente exportado a:\n{0}", "Pont exporté vers :\n{0}", "Ponte esportato in:\n{0}", "橋のエクスポート先：\n{0}", "교량 내보내기 완료:\n{0}", "Most wyeksportowano do:\n{0}", "Ponte exportada para:\n{0}", "Мост экспортирован:\n{0}"
        },
        ["ExportFailed"] = new[]
        {
            "Bridge export failed:\n{0}", "桥梁导出失败：\n{0}", "橋梁匯出失敗：\n{0}", "Brückenexport fehlgeschlagen:\n{0}", "Error al exportar el puente:\n{0}", "Échec de l’exportation du pont :\n{0}", "Esportazione del ponte non riuscita:\n{0}", "橋のエクスポートに失敗：\n{0}", "교량 내보내기 실패:\n{0}", "Eksport mostu nie powiódł się:\n{0}", "Falha ao exportar ponte:\n{0}", "Не удалось экспортировать мост:\n{0}"
        },
        ["ExportPathNotAbsolute"] = new[]
        {
            "Use a complete ZIP path including the drive or network share and filename.",
            "请输入完整的 ZIP 路径，包括盘符或共享目录以及文件名。",
            "請輸入完整的 ZIP 路徑，包括磁碟機代號或網路共用資料夾，以及檔名。",
            "Gib den vollständigen Pfad zur ZIP-Datei mit Laufwerksbuchstaben oder Netzwerkfreigabe und Dateinamen an.",
            "Introduce la ruta completa del archivo ZIP, con la letra de la unidad o el recurso compartido de red y el nombre del archivo.",
            "Saisissez le chemin complet du fichier ZIP, y compris la lettre du lecteur ou le partage réseau et le nom du fichier.",
            "Inserisci il percorso completo del file ZIP, inclusi la lettera dell’unità o la condivisione di rete e il nome del file.",
            "ドライブ文字またはネットワーク共有名とファイル名を含む ZIP ファイルのフルパスを入力してください。",
            "드라이브 문자 또는 네트워크 공유 폴더와 파일 이름을 포함한 ZIP 파일의 전체 경로를 입력하세요.",
            "Podaj pełną ścieżkę do pliku ZIP, uwzględniając literę dysku lub udział sieciowy oraz nazwę pliku.",
            "Informe o caminho completo do arquivo ZIP, incluindo a letra da unidade ou o compartilhamento de rede e o nome do arquivo.",
            "Укажите полный путь к ZIP-файлу, включая букву диска или сетевую папку, а также имя файла."
        },
        ["ExportPathTooLong"] = new[]
        {
            "The ZIP filename or path is too long. Use a shorter filename or choose a shorter path.",
            "ZIP 文件名或路径过长，请缩短文件名或选择更短的路径。",
            "ZIP 檔名或路徑過長，請縮短檔名或選擇較短的路徑。",
            "Der Name oder Pfad der ZIP-Datei ist zu lang. Kürze den Dateinamen oder wähle einen kürzeren Pfad.",
            "Se ha superado la longitud máxima del nombre o de la ruta del archivo ZIP. Acorta el nombre del archivo o elige una ruta más corta.",
            "Le nom ou le chemin du fichier ZIP est trop long. Raccourcissez le nom du fichier ou choisissez un chemin plus court.",
            "Il nome o il percorso del file ZIP è troppo lungo. Abbrevia il nome del file o scegli un percorso più breve.",
            "ZIP ファイルの名前またはパスが長すぎます。ファイル名を短くするか、より短いパスを選択してください。",
            "ZIP 파일 이름이나 경로가 너무 깁니다. 파일 이름을 줄이거나 더 짧은 경로를 선택하세요.",
            "Nazwa pliku ZIP lub jego ścieżka jest za długa. Skróć nazwę pliku lub wybierz krótszą ścieżkę.",
            "O nome ou o caminho do arquivo ZIP é longo demais. Encurte o nome do arquivo ou escolha um caminho mais curto.",
            "Слишком длинное имя или путь к ZIP-файлу. Сократите имя файла или выберите более короткий путь."
        },
        ["ExportRootCidInvalid"] = new[]
        {
            "A selected bridge is missing a valid root .cid file. Check the bridge files before exporting.",
            "所选桥梁缺少有效的根 .cid 文件，请检查桥梁文件后再导出。",
            "所選橋梁缺少有效的根 .cid 檔案，請檢查橋梁檔案後再匯出。",
            "Bei einer ausgewählten Brücke fehlt eine gültige .cid-Datei für das Hauptobjekt. Überprüfe die Brückendateien vor dem Export.",
            "Uno de los puentes seleccionados no tiene un archivo .cid raíz válido. Revisa los archivos del puente antes de exportar.",
            "Un des ponts sélectionnés ne dispose pas d’un fichier .cid racine valide. Vérifiez les fichiers du pont avant l’exportation.",
            "Per uno dei ponti selezionati manca un file .cid radice valido. Controlla i file del ponte prima di esportare.",
            "選択した橋に有効なルート .cid ファイルがありません。橋のファイルを確認してからエクスポートしてください。",
            "선택한 교량에 유효한 루트 .cid 파일이 없습니다. 내보내기 전에 교량 파일을 확인하세요.",
            "Jeden z wybranych mostów nie ma prawidłowego głównego pliku .cid. Przed eksportem sprawdź pliki mostu.",
            "Uma das pontes selecionadas não tem um arquivo .cid raiz válido. Verifique os arquivos da ponte antes de exportar.",
            "У одного из выбранных мостов нет действительного корневого файла .cid. Проверьте файлы моста перед экспортом."
        },
        ["ExportSourceChanged"] = new[]
        {
            "The bridge or city changed during export. Select the bridge again and retry.",
            "导出期间桥梁或城市发生变化。请重新选择桥梁并重试。",
            "匯出期間橋梁或城市發生變更。請重新選擇橋梁並重試。",
            "Die Brücke oder Stadt hat sich während des Exports geändert. Wähle die Brücke erneut aus und versuche es noch einmal.",
            "El puente o la ciudad cambió durante la exportación. Vuelve a seleccionar el puente e inténtalo de nuevo.",
            "Le pont ou la ville a changé pendant l’exportation. Sélectionnez à nouveau le pont et réessayez.",
            "Il ponte o la città è cambiato durante l’esportazione. Seleziona di nuovo il ponte e riprova.",
            "エクスポート中に橋または都市が変更されました。橋を選び直して再試行してください。",
            "내보내는 동안 다리 또는 도시가 변경되었습니다. 다리를 다시 선택하고 재시도하세요.",
            "Podczas eksportu zmienił się most lub miasto. Wybierz most ponownie i spróbuj jeszcze raz.",
            "A ponte ou a cidade mudou durante a exportação. Selecione a ponte novamente e tente de novo.",
            "Во время экспорта изменился мост или город. Снова выберите мост и повторите попытку."
        },
        ["CubeFront"] = new[]
        {
            "Front", "前", "前", "Vorne", "Frente", "Avant", "Fronte", "前", "앞", "Przód", "Frente", "Спереди"
        },
        ["CubeBack"] = new[]
        {
            "Back", "后", "後", "Hinten", "Atrás", "Arrière", "Retro", "後", "뒤", "Tył", "Trás", "Сзади"
        },
        ["CubeLeft"] = new[]
        {
            "Left", "左", "左", "Links", "Izq.", "Gauche", "Sinistra", "左", "왼쪽", "Lewo", "Esq.", "Слева"
        },
        ["CubeRight"] = new[]
        {
            "Right", "右", "右", "Rechts", "Der.", "Droite", "Destra", "右", "오른쪽", "Prawo", "Dir.", "Справа"
        },
        ["CubeTop"] = new[]
        {
            "Top", "顶", "頂", "Oben", "Arriba", "Haut", "Alto", "上", "위", "Góra", "Topo", "Сверху"
        },
        ["CubeBottom"] = new[]
        {
            "Bottom", "底", "底", "Unten", "Abajo", "Bas", "Basso", "下", "아래", "Dół", "Base", "Снизу"
        },
        ["PreviewTitle"] = new[]
        {
            "Preview - {0}", "预览 - {0}", "預覽 - {0}", "Vorschau - {0}", "Vista previa - {0}", "Aperçu - {0}",
            "Anteprima - {0}", "プレビュー - {0}", "미리 보기 - {0}", "Podgląd - {0}", "Prévia - {0}", "Предпросмотр - {0}"
        },
        ["PreviewParallel"] = new[]
        {
            "Parallel", "平行", "平行", "Parallel", "Paralela", "Parallèle", "Parallela", "平行投影", "평행", "Równoległy", "Paralela", "Параллельная"
        },
        ["PreviewPerspective"] = new[]
        {
            "Perspective", "透视", "透視", "Perspektivisch", "Perspectiva", "Perspective", "Prospettiva", "透視投影", "원근", "Perspektywiczny", "Perspectiva", "Перспективная"
        },
        ["PreviewReset"] = new[]
        {
            "Reset camera", "相机复位", "重設攝影機", "Kamera zurücksetzen", "Restablecer cámara", "Réinitialiser la caméra", "Ripristina telecamera", "カメラをリセット", "카메라 초기화", "Resetuj kamerę", "Redefinir câmera", "Сбросить камеру"
        },
        ["SettingsPreview"] = new[]
        {
            "Preview",
            "预览",
            "預覽",
            "Vorschau",
            "Vista previa",
            "Aperçu",
            "Anteprima",
            "プレビュー",
            "미리 보기",
            "Podgląd",
            "Prévia",
            "Предпросмотр"
        },
        ["PreviewScale"] = new[]
        {
            "Render scale (%)",
            "渲染比例 (%)",
            "算繪比例 (%)",
            "Renderskalierung (%)",
            "Escala de renderizado (%)",
            "Échelle de rendu (%)",
            "Scala di rendering (%)",
            "レンダリング倍率 (%)",
            "렌더링 비율 (%)",
            "Skala renderowania (%)",
            "Escala de renderização (%)",
            "Масштаб рендеринга (%)"
        },
        ["PreviewScaleDescription"] = new[]
        {
            "Lower values reduce GPU load in both previews but soften details.",
            "降低比例可减轻两处预览的 GPU 负担，但会降低清晰度。",
            "降低比例可減輕兩處預覽的 GPU 負擔，但會降低清晰度。",
            "Niedrigere Werte entlasten die GPU in beiden Ansichten, verringern aber die Schärfe.",
            "Los valores bajos reducen la carga de la GPU y la nitidez en ambas vistas.",
            "Une valeur plus basse réduit la charge du GPU et la netteté des deux aperçus.",
            "Valori inferiori riducono il carico della GPU e la nitidezza di entrambe le viste.",
            "下げると両方のプレビューで GPU 負荷が軽くなりますが、細部がぼやけます。",
            "값을 낮추면 두 미리 보기에서 GPU 부하와 선명도가 낮아집니다.",
            "Niższe wartości zmniejszają obciążenie GPU i ostrość obu podglądów.",
            "Valores menores reduzem a carga da GPU e a nitidez das duas prévias.",
            "При меньших значениях снижается нагрузка на GPU и чёткость обоих видов."
        },
        ["PreviewSmaaQuality"] = new[]
        {
            "Anti-aliasing quality", "抗锯齿质量", "反鋸齒品質", "Qualität der Kantenglättung", "Calidad del suavizado", "Qualité de l’anticrénelage", "Qualità antialiasing", "アンチエイリアスの品質", "안티앨리어싱 품질", "Jakość wygładzania krawędzi", "Qualidade da suavização de serrilhado", "Качество сглаживания"
        },
        ["PreviewAaOff"] = new[]
        {
            "Off", "关闭", "關閉", "Aus", "Desactivado", "Désactivé", "Disattivato", "オフ", "끄기", "Wyłączone", "Desativado", "Выкл."
        },
        ["PreviewAaLow"] = new[]
        {
            "Low", "低", "低", "Niedrig", "Baja", "Faible", "Bassa", "低", "낮음", "Niska", "Baixa", "Низкое"
        },
        ["PreviewAaMedium"] = new[]
        {
            "Medium", "中", "中", "Mittel", "Media", "Moyenne", "Media", "中", "중간", "Średnia", "Média", "Среднее"
        },
        ["PreviewAaHigh"] = new[]
        {
            "High", "高", "高", "Hoch", "Alta", "Élevée", "Alta", "高", "높음", "Wysoka", "Alta", "Высокое"
        },
        ["PreviewAaUltra"] = new[]
        {
            "Ultra", "超高", "極高", "Ultra", "Ultra", "Ultra", "Ultra", "最高", "매우 높음", "Ultra", "Ultra", "Ультра"
        },
        ["PreviewSmaaQualityDescription"] = new[]
        {
            "Smooth bridge edges in both previews.",
            "平滑主界面和详情预览中的桥梁边缘。",
            "平滑主畫面與詳細預覽中的橋梁邊緣。",
            "Glättet Brückenkanten in beiden Ansichten.",
            "Suaviza los bordes del puente en ambas vistas.",
            "Lisse les contours du pont dans les deux aperçus.",
            "Smussa i bordi del ponte in entrambe le viste.",
            "両方のプレビューで橋の輪郭を滑らかにします。",
            "두 미리 보기에서 다리 윤곽을 부드럽게 합니다.",
            "Wygładza krawędzie mostu w obu podglądach.",
            "Suaviza as bordas da ponte nas duas prévias.",
            "Сглаживает контуры моста в обоих видах."
        },
        ["PreviewFov"] = new[]
        {
            "Field of view (FOV)",
            "视场角（FOV）",
            "視場角（FOV）",
            "Sichtfeld (FOV)",
            "Campo de visión (FOV)",
            "Champ de vision (FOV)",
            "Campo visivo (FOV)",
            "視野角（FOV）",
            "시야각 (FOV)",
            "Pole widzenia (FOV)",
            "Campo de visão (FOV)",
            "Угол обзора (FOV)"
        },
        ["PreviewFovDescription"] = new[]
        {
            "Horizontal field of view in degrees for perspective previews only.",
            "设置预览透视模式下的横向视场角，单位为度。平行模式不受影响。",
            "設定預覽透視模式下的水平視場角，單位為度。平行模式不受影響。",
            "Horizontales Sichtfeld in Grad für die perspektivische Vorschau.",
            "Campo de visión horizontal en grados para la vista previa en perspectiva.",
            "Champ de vision horizontal en degrés pour l’aperçu en perspective.",
            "Campo visivo orizzontale in gradi per l’anteprima in prospettiva.",
            "プレビューの透視投影時の水平視野角を度単位で設定します。",
            "미리보기의 원근 모드에서 수평 시야각을 도 단위로 설정합니다.",
            "Poziome pole widzenia w stopniach dla podglądu perspektywicznego.",
            "Campo de visão horizontal em graus na prévia em perspectiva.",
            "Горизонтальный угол обзора в градусах для предпросмотра в перспективе."
        },
        ["PreviewFps"] = new[]
        {
            "Preview frame limit (FPS)",
            "预览帧率上限 (FPS)",
            "預覽幀率上限 (FPS)",
            "Bildratenlimit (FPS)",
            "Límite de fotogramas (FPS)",
            "Limite de fréquence (FPS)",
            "Limite fotogrammi (FPS)",
            "フレームレート上限 (FPS)",
            "프레임 제한 (FPS)",
            "Limit klatek (FPS)",
            "Limite de quadros (FPS)",
            "Ограничение частоты кадров (FPS)"
        },
        ["PreviewFpsDescription"] = new[]
        {
            "Limits camera updates in detail view. 0 follows the game.",
            "限制详情页移动视角时的预览帧率。0 表示跟随游戏。",
            "限制詳細預覽中移動視角時的幀率。0 表示跟隨遊戲。",
            "Begrenzt die Bildrate bei Kamerabewegungen in der Detailansicht. 0 folgt dem Spiel.",
            "Limita los FPS al mover la cámara en la vista detallada. 0 usa los del juego.",
            "Limite les FPS en déplaçant la caméra en vue détaillée. 0 suit le jeu.",
            "Limita gli FPS durante il movimento della telecamera nella vista dettagliata. 0 segue il gioco.",
            "詳細画面でカメラ操作中の FPS を制限します。0 でゲームに合わせます。",
            "상세 보기에서 카메라 이동 시 FPS를 제한합니다. 0이면 게임 설정을 따릅니다.",
            "Ogranicza FPS podczas ruchu kamery w widoku szczegółowym. 0 oznacza tempo gry.",
            "Limita os FPS ao mover a câmera na vista detalhada. 0 segue o jogo.",
            "Ограничивает FPS при движении камеры в подробном виде. 0 — частота игры."
        },
        ["SettingsGeneral"] = new[]
        {
            "General", "常规", "一般", "Allgemein", "General", "Général",
            "Generale", "一般", "일반", "Ogólne", "Geral", "Общие"
        },
        ["SettingsRecovery"] = new[]
        {
            "Backups and self-check", "备份与自检", "備份與自我檢查", "Sicherungen und Selbstprüfung", "Copias de seguridad y autocomprobación", "Sauvegardes et autodiagnostic",
            "Backup e autodiagnosi", "バックアップと自己診断", "백업 및 자체 점검", "Kopie zapasowe i autodiagnostyka", "Backups e autoverificação", "Резервные копии и самопроверка"
        },
        ["SettingsDanger"] = new[]
        {
            "Dangerous operations", "危险操作", "危險操作", "Gefährliche Aktionen", "Operaciones peligrosas", "Opérations dangereuses",
            "Operazioni pericolose", "危険な操作", "위험한 작업", "Niebezpieczne operacje", "Operações perigosas", "Опасные операции"
        },
        ["BridgeAssetDescription"] = new[]
        {
            "This bridge was created with Bridge Builder. Please use the Bridge Builder mod to manage this asset.",
            "本桥梁由 Bridge Builder 生成。请通过 Bridge Builder 模组管理此资产。",
            "本橋梁由 Bridge Builder 產生。請透過 Bridge Builder 模組管理此資產。",
            "Diese Brücke wurde mit Bridge Builder erstellt. Bitte verwenden Sie die Mod Bridge Builder zur Verwaltung dieses Objekts.",
            "Este puente se ha creado con Bridge Builder. Utilice el mod Bridge Builder para gestionar este recurso.",
            "Ce pont a été créé avec Bridge Builder. Veuillez utiliser le mod Bridge Builder pour gérer cet élément.",
            "Questo ponte è stato creato con Bridge Builder. Utilizzare la mod Bridge Builder per gestire questa risorsa.",
            "この橋は Bridge Builder で作成されました。このアセットの管理には Bridge Builder MOD をご利用ください。",
            "이 교량은 Bridge Builder로 생성되었습니다. 이 에셋을 관리하려면 Bridge Builder 모드를 사용해 주십시오.",
            "Ten most został utworzony za pomocą Bridge Builder. Do zarządzania tym zasobem proszę używać modyfikacji Bridge Builder.",
            "Esta ponte foi criada com o Bridge Builder. Utilize o mod Bridge Builder para gerenciar este recurso.",
            "Этот мост создан с помощью Bridge Builder. Для управления этим объектом используйте мод Bridge Builder."
        },
        ["ContinueRemoval"] = new[]
        {
            "Continue removal",
            "继续移除",
            "繼續移除",
            "Entfernung fortsetzen",
            "Continuar eliminación",
            "Poursuivre la suppression",
            "Continua la rimozione",
            "削除を続行",
            "제거 계속",
            "Kontynuuj usuwanie",
            "Continuar remoção",
            "Продолжить удаление"
        },
        ["Warning"] = new[]
        {
            "Warning", "警告", "警告", "Warnung", "Advertencia", "Avertissement",
            "Avvertenza", "警告", "경고", "Ostrzeżenie", "Aviso", "Предупреждение"
        },
        ["RemoveAllBridgesLabel"] = new[]
        {
            "Remove all Bridge Builder bridges", "移除所有 Bridge Builder 桥梁", "移除所有 Bridge Builder 橋梁",
            "Alle Bridge-Builder-Brücken entfernen", "Eliminar todos los puentes de Bridge Builder", "Supprimer tous les ponts Bridge Builder",
            "Rimuovi tutti i ponti di Bridge Builder", "Bridge Builder の橋をすべて削除", "Bridge Builder 교량 모두 제거",
            "Usuń wszystkie mosty Bridge Builder", "Remover todas as pontes do Bridge Builder", "Удалить все мосты Bridge Builder"
        },
        ["RemoveAllBridgesDescription"] = new[]
        {
            "Permanently delete all local Bridge Builder bridges. Removes their networks from the current city and affects other saves using these assets. Confirmation required.",
            "永久删除本地所有 Bridge Builder 桥梁。会移除当前城市中的相关路网，并影响使用这些资产的其他存档。需要确认。",
            "永久刪除本機所有 Bridge Builder 橋梁。會移除目前城市中的相關路網，並影響使用這些資產的其他存檔。需要確認。",
            "Alle lokalen Bridge-Builder-Brücken dauerhaft löschen. Entfernt ihre Netze aus der aktuellen Stadt und betrifft andere Spielstände mit diesen Assets. Bestätigung erforderlich.",
            "Elimina permanentemente todos los puentes locales de Bridge Builder, sus redes de la ciudad actual y afecta a otras partidas que usen estos recursos. Requiere confirmación.",
            "Supprime définitivement tous les ponts Bridge Builder locaux et leurs réseaux dans la ville actuelle. Affecte les autres sauvegardes utilisant ces ressources. Confirmation requise.",
            "Elimina definitivamente tutti i ponti locali di Bridge Builder e le relative reti nella città attuale. Interessa anche gli altri salvataggi che usano queste risorse. Richiede conferma.",
            "ローカルの Bridge Builder の橋をすべて完全に削除します。現在の都市の関連ネットワークを撤去し、同じアセットを使う他のセーブにも影響します。確認が必要です。",
            "로컬 Bridge Builder 교량을 모두 영구 삭제합니다. 현재 도시의 관련 도로망을 제거하며 같은 에셋을 사용하는 다른 저장 파일에도 영향을 줍니다. 확인이 필요합니다.",
            "Trwale usuwa wszystkie lokalne mosty Bridge Builder i ich sieci z bieżącego miasta. Wpływa też na inne zapisy używające tych zasobów. Wymaga potwierdzenia.",
            "Exclui permanentemente todas as pontes locais do Bridge Builder e suas redes da cidade atual. Afeta outros jogos salvos que usam esses recursos. Exige confirmação.",
            "Безвозвратно удаляет все локальные мосты Bridge Builder и их сети из текущего города. Затрагивает другие сохранения с этими объектами. Требуется подтверждение."
        },
        ["RemoveAllBridgesConfirm"] = new[]
        {
            "Permanently delete all Bridge Builder bridges? All bridges created with Bridge Builder on the map will also be removed. This action is irreversible. Other saves that use these bridges may report them missing.",
            "是否永久删除全部 Bridge Builder 桥梁？地图中由 Bridge Builder 创建的所有桥梁也将一并移除。此操作不可撤销。其他使用这些桥的存档可能会提示桥梁资产缺失。",
            "是否永久刪除全部 Bridge Builder 橋梁？地圖中由 Bridge Builder 建立的所有橋梁也將一併移除。此操作無法復原。其他使用這些橋的存檔可能會提示橋梁資產遺失。",
            "Sollen alle Bridge-Builder-Brücken endgültig gelöscht werden? Auch alle mit Bridge Builder erstellten Brücken auf der Karte werden entfernt. Dieser Vorgang ist unwiderruflich. In anderen Spielständen, die diese Brücken verwenden, können sie anschließend fehlen.",
            "¿Desea borrar definitivamente todos los puentes de Bridge Builder? También se retirarán del mapa todos los puentes creados con Bridge Builder. Esta acción es irreversible. Los puentes podrían faltar en otras partidas guardadas que los usen.",
            "Souhaitez-vous effacer définitivement tous les ponts Bridge Builder ? Tous les ponts créés avec Bridge Builder sur la carte seront également retirés. Cette action est irréversible. Ces ponts risquent de manquer dans les autres sauvegardes qui les utilisent.",
            "Desidera eliminare definitivamente tutti i ponti di Bridge Builder? Verranno rimossi anche tutti i ponti creati con Bridge Builder presenti sulla mappa. Questa azione è irreversibile. I ponti potrebbero mancare negli altri salvataggi che li utilizzano.",
            "Bridge Builder の橋をすべて完全に削除しますか？マップ上にある Bridge Builder で作成された橋もすべて撤去されます。この操作は元に戻せません。これらの橋を使用する他のセーブデータで、橋のアセットが見つからなくなる場合があります。",
            "Bridge Builder 교량 전체를 영구 삭제하시겠습니까? 지도에서 Bridge Builder로 생성된 모든 교량도 함께 제거됩니다. 이 작업은 되돌릴 수 없습니다. 이 교량들을 사용하는 다른 저장 파일에서 교량 에셋이 누락될 수 있습니다.",
            "Czy usunąć bezpowrotnie wszystkie mosty Bridge Builder? Z mapy zostaną również usunięte wszystkie mosty utworzone za pomocą Bridge Builder. Ta operacja jest nieodwracalna. W innych zapisach gry, które korzystają z tych mostów, może ich zabraknąć.",
            "Deseja excluir definitivamente todas as pontes do Bridge Builder? Todas as pontes criadas com o Bridge Builder presentes no mapa também serão removidas. Esta ação é irreversível. As pontes podem ficar indisponíveis em outros jogos salvos que as utilizam.",
            "Удалить все мосты Bridge Builder без возможности восстановления? Все мосты, созданные с помощью Bridge Builder и размещённые на карте, также будут удалены. Это действие необратимо. В других сохранениях, где используются эти мосты, они могут оказаться недоступны."
        },
        ["RemoveAllBridgesDone"] = new[]
        {
            "Cleanup successful", "清理成功", "清理成功", "Bereinigung erfolgreich",
            "Limpieza completada", "Nettoyage réussi", "Pulizia completata", "クリーンアップ完了",
            "정리 완료", "Czyszczenie zakończone", "Limpeza concluída", "Очистка завершена"
        },
        ["RemoveAllBridgesFailed"] = new[]
        {
            "Some bridges could not be fully removed. See the Bridge Builder log for details.",
            "部分桥梁未能完全移除。请查看 Bridge Builder 日志了解详情。",
            "部分橋梁未能完全移除。請查看 Bridge Builder 日誌了解詳情。",
            "Einige Brücken konnten nicht vollständig entfernt werden. Details stehen im Bridge-Builder-Protokoll.",
            "No se pudieron eliminar por completo algunos puentes. Consulta el registro de Bridge Builder.",
            "Certains ponts n’ont pas pu être entièrement supprimés. Consultez le journal de Bridge Builder.",
            "Non è stato possibile rimuovere completamente alcuni ponti. Consulta il registro di Bridge Builder.",
            "一部の橋を完全に削除できませんでした。Bridge Builder のログを確認してください。",
            "일부 교량을 완전히 제거하지 못했습니다. Bridge Builder 로그를 확인하십시오.",
            "Nie udało się całkowicie usunąć niektórych mostów. Sprawdź dziennik Bridge Builder.",
            "Não foi possível remover completamente algumas pontes. Consulte o log do Bridge Builder.",
            "Некоторые мосты не удалось удалить полностью. Подробности в журнале Bridge Builder."
        },
        ["BridgeSelfCheckLabel"] = new[]
        {
            "Bridge self-check", "桥梁自检", "橋梁自檢", "Brückenprüfung", "Comprobación de puentes", "Vérification des ponts",
            "Controllo dei ponti", "橋の自己診断", "교량 자가 진단", "Kontrola mostów", "Verificação de pontes", "Проверка мостов"
        },
        ["BridgeSelfCheckDescription"] = new[]
        {
            "Check this mod's bridge assets and recover damaged assets. Available in the main menu; return there after closing your city.",
            "检查本模组的桥梁资产并处理受损资产。仅在主菜单可用；请退出城市后返回主菜单。",
            "檢查本模組的橋梁資產並處理受損資產。僅在主選單可用；請退出城市後返回主選單。",
            "Brücken-Assets dieses Mods prüfen und beschädigte Assets wiederherstellen. Nur im Hauptmenü verfügbar; verlasse zuerst deine Stadt.",
            "Comprueba y recupera los recursos dañados de puentes de este mod. Disponible en el menú principal; sal primero de tu ciudad.",
            "Vérifie les ressources de ponts de ce mod et récupère celles endommagées. Disponible dans le menu principal ; quittez d’abord votre ville.",
            "Controlla le risorse dei ponti di questa mod e recupera quelle danneggiate. Disponibile nel menu principale; esci prima dalla città.",
            "この MOD の橋アセットを確認し、破損したアセットを処理します。メインメニューでのみ利用できます。都市を終了して戻ってください。",
            "이 모드의 교량 에셋을 검사하고 손상된 에셋을 복구합니다. 메인 메뉴에서만 사용할 수 있습니다. 먼저 도시에서 나가세요.",
            "Sprawdza zasoby mostów tego moda i odzyskuje uszkodzone zasoby. Dostępne w menu głównym; najpierw wyjdź z miasta.",
            "Verifica os recursos de pontes deste mod e recupera os danificados. Disponível no menu principal; saia da cidade primeiro.",
            "Проверяет мосты этого мода и восстанавливает повреждённые ресурсы. Доступно в главном меню; сначала выйдите из города."
        },
        ["BridgeSelfCheckMigrated"] = new[]
        {
            "Migrated {0} bridges to the latest format.",
            "已迁移 {0} 座桥梁至最新格式。",
            "已遷移 {0} 座橋梁至最新格式。",
            "{0} Brücken wurden in das neueste Format migriert.",
            "Se han migrado {0} puentes al formato más reciente.",
            "{0} ponts ont été migrés vers le format le plus récent.",
            "{0} ponti sono stati migrati al formato più recente.",
            "{0} 基の橋を最新形式に移行しました。",
            "교량 {0}개를 최신 형식으로 마이그레이션했습니다.",
            "Liczba mostów przeniesionych do najnowszego formatu: {0}.",
            "{0} pontes foram migradas para o formato mais recente.",
            "Мосты переведены в новейший формат: {0}."
        },
        ["BridgeSelfCheckRemoved"] = new[]
        {
            "Removed {0} bridges with complete backups.",
            "已移除 {0} 座桥梁，且已完整备份。",
            "已移除 {0} 座橋梁，且已完整備份。",
            "{0} Brücken wurden mit vollständiger Sicherung entfernt.",
            "Se han eliminado {0} puentes con copias de seguridad completas.",
            "{0} ponts ont été supprimés avec des sauvegardes complètes.",
            "{0} ponti sono stati rimossi con backup completi.",
            "{0} 基の橋を完全にバックアップして削除しました。",
            "교량 {0}개를 완전히 백업한 후 제거했습니다.",
            "Liczba usuniętych mostów z pełną kopią zapasową: {0}.",
            "{0} pontes foram removidas com backups completos.",
            "Удалено мостов с полными резервными копиями: {0}."
        },
        ["BridgeSelfCheckRemovedWithoutBackup"] = new[]
        {
            "Removed {0} bridges, but their backups failed or are incomplete.",
            "已移除 {0} 座桥梁，但备份失败或不完整。",
            "已移除 {0} 座橋梁，但備份失敗或不完整。",
            "{0} Brücken wurden entfernt, aber ihre Sicherungen sind fehlgeschlagen oder unvollständig.",
            "Se han eliminado {0} puentes, pero sus copias de seguridad fallaron o están incompletas.",
            "{0} ponts ont été supprimés, mais leurs sauvegardes ont échoué ou sont incomplètes.",
            "{0} ponti sono stati rimossi, ma i backup non sono riusciti o sono incompleti.",
            "{0} 基の橋を削除しましたが、バックアップに失敗したか、不完全です。",
            "교량 {0}개를 제거했지만 백업에 실패했거나 백업이 불완전합니다.",
            "Liczba usuniętych mostów z nieudaną lub niepełną kopią zapasową: {0}.",
            "{0} pontes foram removidas, mas seus backups falharam ou estão incompletos.",
            "Удалено мостов с неудачной или неполной резервной копией: {0}."
        },
        ["BridgeSelfCheckIncomplete"] = new[]
        {
            "Processing remains unfinished for {0} bridges. See the Bridge Builder log for details.",
            "{0} 座桥梁尚未完成处理。详情请查看 Bridge Builder 日志。",
            "{0} 座橋梁尚未完成處理。詳情請查看 Bridge Builder 日誌。",
            "Die Verarbeitung von {0} Brücken ist nicht abgeschlossen. Details stehen im Bridge Builder-Protokoll.",
            "El procesamiento de {0} puentes sigue sin completarse. Consulta el registro de Bridge Builder.",
            "Le traitement de {0} ponts reste inachevé. Consultez le journal de Bridge Builder.",
            "L’elaborazione di {0} ponti è ancora incompleta. Consulta il registro di Bridge Builder.",
            "{0} 基の橋の処理が未完了です。詳細は Bridge Builder のログを確認してください。",
            "교량 {0}개의 처리가 완료되지 않았습니다. 자세한 내용은 Bridge Builder 로그를 확인하세요.",
            "Przetwarzanie mostów pozostaje nieukończone: {0}. Szczegóły w dzienniku Bridge Builder.",
            "O processamento de {0} pontes permanece incompleto. Consulte o registro do Bridge Builder.",
            "Обработка мостов не завершена: {0}. Подробности в журнале Bridge Builder."
        },
        ["BridgeSelfCheckRestart"] = new[]
        {
            "The game will restart shortly.",
            "游戏即将重启。",
            "遊戲即將重新啟動。",
            "Das Spiel wird in Kürze neu gestartet.",
            "El juego se reiniciará en breve.",
            "Le jeu va bientôt redémarrer.",
            "Il gioco si riavvierà a breve.",
            "ゲームはまもなく再起動します。",
            "게임이 곧 다시 시작됩니다.",
            "Gra wkrótce uruchomi się ponownie.",
            "O jogo será reiniciado em breve.",
            "Игра скоро перезапустится."
        },
        ["BridgeSelfCheckUnfinishedWarning"] = new[]
        {
            "Restarting alone does not resolve unfinished operations.",
            "重启本身不会解决未完成的处理。",
            "重新啟動本身不會解決未完成的處理。",
            "Ein Neustart allein behebt unvollständige Vorgänge nicht.",
            "Reiniciar por sí solo no resuelve las operaciones pendientes.",
            "Un redémarrage seul ne résout pas les opérations inachevées.",
            "Il solo riavvio non risolve le operazioni incomplete.",
            "再起動だけでは未完了の処理は解決しません。",
            "다시 시작하는 것만으로는 미완료 작업이 해결되지 않습니다.",
            "Sam restart nie rozwiązuje nieukończonych operacji.",
            "Reiniciar por si só não resolve as operações incompletas.",
            "Сам по себе перезапуск не завершает незаконченные операции."
        },
        ["RecoveryLocationLabel"] = new[]
        {
            "Recovery copy location",
            "恢复副本位置",
            "復原副本位置",
            "Speicherort der Wiederherstellungskopien",
            "Ubicación de las copias de recuperación",
            "Emplacement des copies de récupération",
            "Percorso delle copie di recupero",
            "復元用コピーの保存先",
            "복구 사본 위치",
            "Lokalizacja kopii odzyskiwania",
            "Local das cópias de recuperação",
            "Расположение копий для восстановления"
        },
        ["RecoveryOpenLabel"] = new[]
        {
            "Open backup directory",
            "打开备份目录",
            "開啟備份目錄",
            "Sicherungsordner öffnen",
            "Abrir carpeta de copias de seguridad",
            "Ouvrir le dossier de sauvegarde",
            "Aprire la cartella di backup",
            "バックアップフォルダーを開く",
            "백업 폴더 열기",
            "Otwórz folder kopii zapasowych",
            "Abrir pasta de backup",
            "Открыть папку резервных копий"
        },
        ["RecoveryRestartLabel"] = new[]
        {
            "Restart game", "重启游戏", "重新啟動遊戲", "Spiel neu starten",
            "Reiniciar el juego", "Redémarrer le jeu", "Riavvia il gioco",
            "ゲームを再起動", "게임 재시작", "Uruchom grę ponownie",
            "Reiniciar o jogo", "Перезапустить игру"
        },
        ["RecoveryLocationDescription"] = new[]
        {
            "Select the folder for new recovery copies. Existing copies remain in their original location. An empty value restores the default folder.",
            "选择新恢复副本的保存目录。已有副本保留在原位置。留空将恢复默认目录。",
            "選擇新復原副本的儲存目錄。既有副本保留於原位置。留空將恢復預設目錄。",
            "Wählen Sie den Ordner für neue Wiederherstellungskopien. Vorhandene Kopien bleiben am bisherigen Ort. Ein leeres Feld stellt den Standardordner wieder her.",
            "Seleccione la carpeta para las nuevas copias de recuperación. Las copias existentes permanecen en su ubicación original. Dejar el campo vacío restaura la carpeta predeterminada.",
            "Sélectionnez le dossier des nouvelles copies de récupération. Les copies existantes restent à leur emplacement initial. Une valeur vide rétablit le dossier par défaut.",
            "Selezionare la cartella per le nuove copie di recupero. Le copie esistenti rimangono nel percorso originale. Un valore vuoto ripristina la cartella predefinita.",
            "新しい復元用コピーの保存先を選択します。既存のコピーは元の場所に残ります。空欄にすると既定のフォルダーに戻ります。",
            "새 복구 사본을 저장할 폴더를 선택합니다. 기존 사본은 원래 위치에 유지됩니다. 비워 두면 기본 폴더로 복원됩니다.",
            "Wybierz folder dla nowych kopii odzyskiwania. Istniejące kopie pozostaną w dotychczasowej lokalizacji. Puste pole przywraca folder domyślny.",
            "Selecione a pasta para novas cópias de recuperação. As cópias existentes permanecem no local original. Um valor vazio restaura a pasta padrão.",
            "Выберите папку для новых копий восстановления. Существующие копии останутся на прежнем месте. Пустое поле восстанавливает папку по умолчанию."
        },
        ["RecoveryInvalidLocation"] = new[]
        {
            "Select a valid absolute folder path. The previous recovery location has been retained.",
            "请选择有效的文件夹绝对路径。已保留原恢复副本位置。",
            "請選擇有效的資料夾絕對路徑。已保留原復原副本位置。",
            "Wählen Sie einen gültigen absoluten Ordnerpfad. Der bisherige Speicherort wurde beibehalten.",
            "Seleccione una ruta absoluta de carpeta válida. Se ha conservado la ubicación anterior.",
            "Sélectionnez un chemin absolu de dossier valide. L’emplacement précédent a été conservé.",
            "Selezionare un percorso assoluto di cartella valido. Il percorso precedente è stato mantenuto.",
            "有効なフォルダーの絶対パスを選択してください。以前の保存先は保持されています。",
            "유효한 폴더의 절대 경로를 선택하십시오. 이전 복구 위치가 유지되었습니다.",
            "Wybierz prawidłową bezwzględną ścieżkę folderu. Zachowano poprzednią lokalizację.",
            "Selecione um caminho absoluto de pasta válido. O local anterior foi mantido.",
            "Выберите допустимый абсолютный путь к папке. Прежнее расположение сохранено."
        },
        ["RecoveryOpenFailed"] = new[]
        {
            "The recovery folder could not be opened. Check the path and access permissions shown in the mod settings.",
            "无法打开恢复副本文件夹。请检查模组设置中显示的路径及其访问权限。",
            "無法開啟復原副本資料夾。請檢查模組設定顯示的路徑及其存取權限。",
            "Der Wiederherstellungsordner konnte nicht geöffnet werden. Prüfen Sie den Pfad und die Zugriffsrechte in den Mod-Einstellungen.",
            "No se pudo abrir la carpeta de recuperación. Compruebe la ruta y los permisos de acceso en los ajustes del mod.",
            "Impossible d’ouvrir le dossier de récupération. Vérifiez le chemin et les droits d’accès dans les paramètres du mod.",
            "Impossibile aprire la cartella di recupero. Verificare il percorso e i permessi di accesso nelle impostazioni della mod.",
            "復元用フォルダーを開けませんでした。MOD 設定に表示されているパスとアクセス権を確認してください。",
            "복구 폴더를 열 수 없습니다. 모드 설정에 표시된 경로와 접근 권한을 확인하십시오.",
            "Nie można otworzyć folderu odzyskiwania. Sprawdź ścieżkę i uprawnienia dostępu w ustawieniach moda.",
            "Não foi possível abrir a pasta de recuperação. Verifique o caminho e as permissões de acesso nas configurações do mod.",
            "Не удалось открыть папку восстановления. Проверьте путь и права доступа в настройках мода."
        },
        ["OK"] = new[]
        {
            "OK", "确定", "確定", "OK", "Aceptar", "OK",
            "OK", "確認", "확인", "OK", "OK", "ОК"
        },
        ["CustomRoad"] = new[]
        {
            "+ Custom road", "+ 自定义道路", "+ 自訂道路", "+ Eigene Straße",
            "+ Vía personalizada", "+ Route personnalisée", "+ Strada personalizzata",
            "+ カスタム道路", "+ 사용자 지정 도로", "+ Własna droga", "+ Via personalizada", "+ Своя дорога"
        },
        ["RoadBuilderRequired"] = new[]
        {
            "Creating custom roads requires the optional Road Builder mod to be installed and enabled. Existing roads and tracks can be used without it.",
            "创建自定义道路需要安装并启用可选模组 Road Builder。使用已有道路和轨道不需要此模组。",
            "建立自訂道路需要安裝並啟用選用模組 Road Builder。使用現有道路與軌道不需要此模組。",
            "Eigene Straßen benötigen das optionale Mod Road Builder (installiert und aktiviert). Vorhandene Straßen und Gleise funktionieren ohne dieses Mod.",
            "Para crear vías personalizadas, instala y activa el mod opcional Road Builder. No es necesario para usar vías existentes.",
            "La création de routes personnalisées nécessite le mod facultatif Road Builder, installé et activé. Les routes et voies existantes restent utilisables sans lui.",
            "Per creare strade personalizzate, installa e attiva la mod opzionale Road Builder. Non serve per usare strade e binari esistenti.",
            "カスタム道路の作成には任意の MOD Road Builder のインストールと有効化が必要です。既存の道路や線路には不要です。",
            "사용자 지정 도로를 만들려면 선택 모드인 Road Builder를 설치하고 활성화하세요. 기존 도로와 선로에는 필요하지 않습니다.",
            "Tworzenie własnych dróg wymaga zainstalowanego i włączonego opcjonalnego moda Road Builder. Istniejące drogi i tory działają bez niego.",
            "Para criar vias personalizadas, instale e ative o mod opcional Road Builder. Vias e trilhos existentes podem ser usados sem ele.",
            "Для создания своих дорог установите и включите необязательный мод Road Builder. Существующие дороги и пути доступны без него."
        },
        ["RoadBuilderOpenFailed"] = new[]
        {
            "Road Builder is loaded, but its interface could not be opened. Try its own toolbar button. Your bridge selection has been kept.",
            "Road Builder 已加载，但无法打开其界面。请尝试使用该模组自己的工具栏按钮。当前桥梁选择已保留。",
            "Road Builder 已載入，但無法開啟其介面。請嘗試使用該模組自己的工具列按鈕。目前橋梁選擇已保留。",
            "Road Builder ist geladen, aber die Oberfläche konnte nicht geöffnet werden. Nutze dessen Symbolleiste. Die Brückenauswahl bleibt erhalten.",
            "Road Builder está cargado, pero no se pudo abrir. Prueba su botón de herramientas. La selección del puente se conserva.",
            "Road Builder est chargé, mais son interface ne s’ouvre pas. Essayez son bouton dans la barre d’outils. Votre sélection est conservée.",
            "Road Builder è caricato, ma non si apre. Prova il suo pulsante nella barra strumenti. La selezione del ponte è conservata.",
            "Road Builder は読み込み済みですが、画面を開けませんでした。専用のツールバーボタンをお試しください。橋の選択は保持されています。",
            "Road Builder가 로드되었지만 화면을 열 수 없습니다. 해당 모드의 도구 모음 버튼을 사용하세요. 교량 선택은 유지됩니다.",
            "Road Builder jest załadowany, ale nie można go otworzyć. Użyj jego przycisku na pasku narzędzi. Wybór mostu został zachowany.",
            "Road Builder está carregado, mas a interface não abriu. Tente o botão na barra de ferramentas do mod. A seleção da ponte foi mantida.",
            "Road Builder загружен, но интерфейс не открылся. Попробуйте его кнопку на панели инструментов. Выбор моста сохранён."
        },
        ["ActivateLocked"] = new[]
        {
            "Unlock the original bridge before building this bridge.",
            "需要先解锁原型桥梁，才能建造此桥梁。",
            "需要先解鎖原型橋梁，才能建造此橋梁。",
            "Schalte zuerst die ursprüngliche Brücke frei.",
            "Desbloquea primero el puente original.",
            "Débloquez d’abord le pont d’origine.",
            "Sblocca prima il ponte originale.",
            "建設するには元の橋をアンロックしてください。",
            "건설하려면 원형 교량을 먼저 잠금 해제하세요.",
            "Najpierw odblokuj oryginalny most.",
            "Desbloqueie primeiro a ponte original.",
            "Сначала разблокируйте исходный мост."
        },
        ["CreatedLocked"] = new[]
        {
            "Created “{0}”. Unlock the original bridge before building it.",
            "已创建“{0}”。需要先解锁原型桥梁才能建造。",
            "已建立「{0}」。需要先解鎖原型橋梁才能建造。",
            "„{0}“ erstellt. Schalte vor dem Bau die ursprüngliche Brücke frei.",
            "«{0}» creado. Desbloquea el puente original para construirlo.",
            "« {0} » créé. Débloquez le pont d’origine pour le construire.",
            "Creato “{0}”. Sblocca il ponte originale per costruirlo.",
            "「{0}」を作成しました。建設には元の橋のアンロックが必要です。",
            "‘{0}’ 생성 완료. 건설하려면 원형 교량을 잠금 해제하세요.",
            "Utworzono „{0}”. Odblokuj oryginalny most, aby go zbudować.",
            "“{0}” criada. Desbloqueie a ponte original para construí-la.",
            "Мост «{0}» создан. Для строительства разблокируйте исходный мост."
        },
        ["SameDirection"] = new[]
        {
            "Same direction", "同向", "同向", "Gleichgerichtet", "Mismo sentido", "Même sens",
            "Stesso senso", "同方向", "같은 방향", "Ten sam kierunek", "Mesmo sentido", "Одно направление"
        },
        ["OppositeDirection"] = new[]
        {
            "Opposite directions", "反向", "反向", "Gegenläufig", "Sentidos opuestos", "Sens opposés",
            "Sensi opposti", "逆方向", "반대 방향", "Przeciwne kierunki", "Sentidos opostos", "Противоположные направления"
        },
        ["LowerDeckOpposite"] = new[]
        {
            "Opposite directions on upper and lower decks", "上下层方向相反", "上下層方向相反",
            "Obere und untere Ebene in Gegenrichtung", "Sentidos opuestos en los dos niveles",
            "Sens opposés sur les deux niveaux", "Direzioni opposte sui due livelli", "上下層を逆方向にする",
            "상하층을 반대 방향으로", "Przeciwne kierunki na obu poziomach",
            "Sentidos opostos nos dois níveis", "Противоположные направления на ярусах"
        },
        ["SearchPlaceholder"] = new[]
        {
            "Search...", "搜索……", "搜尋……", "Suchen...", "Buscar...", "Rechercher...",
            "Cerca...", "検索...", "검색...", "Szukaj...", "Pesquisar...", "Поиск..."
        },
        ["SearchNetworks"] = new[]
        {
            "Search roads or tracks…", "搜索道路或轨道…", "搜尋道路或軌道…", "Straßen oder Gleise suchen…", "Buscar carreteras o vías…", "Rechercher routes ou voies…", "Cerca strade o binari…", "道路・軌道を検索…", "도로 또는 선로 검색…", "Szukaj dróg lub torów…", "Buscar vias ou trilhos…", "Поиск дорог или путей…"
        },
        ["SearchStyles"] = new[]
        {
            "Search bridge styles…", "搜索桥梁类型…", "搜尋橋梁類型…", "Brückentypen suchen…", "Buscar tipos de puente…", "Rechercher des types de pont…", "Cerca tipi di ponte…", "橋の種類を検索…", "교량 유형 검색…", "Szukaj typów mostów…", "Buscar tipos de ponte…", "Поиск типов мостов…"
        },
        ["SearchBridges"] = new[]
        {
            "Search bridges by name…",
            "按名称搜索桥梁……",
            "依名稱搜尋橋梁……",
            "Brücken nach Namen suchen…",
            "Buscar puentes por nombre…",
            "Rechercher des ponts par nom…",
            "Cerca ponti per nome…",
            "名前で橋を検索…",
            "이름으로 교량 검색…",
            "Szukaj mostów według nazwy…",
            "Buscar pontes por nome…",
            "Поиск мостов по названию…"
        },
        ["AllBridgeTypes"] = new[]
        {
            "All bridge types", "全部桥型", "全部橋型", "Alle Brückentypen", "Todos los tipos de puente", "Tous les types de ponts", "Tutti i tipi di ponte", "すべての橋種", "모든 교량 유형", "Wszystkie typy mostów", "Todos os tipos de ponte", "Все типы мостов"
        },
        ["FamilySuspension"] = new[]
        {
            "Suspension bridges", "悬索桥", "懸索橋", "Hängebrücken", "Puentes colgantes", "Ponts suspendus", "Ponti sospesi", "吊橋", "현수교", "Mosty wiszące", "Pontes suspensas", "Висячие мосты"
        },
        ["FamilyCableStayed"] = new[]
        {
            "Cable-stayed bridges", "斜拉桥", "斜張橋", "Schrägseilbrücken", "Puentes atirantados", "Ponts à haubans", "Ponti strallati", "斜張橋", "사장교", "Mosty wantowe", "Pontes estaiadas", "Вантовые мосты"
        },
        ["FamilyArch"] = new[]
        {
            "Arch bridges", "拱桥", "拱橋", "Bogenbrücken", "Puentes de arco", "Ponts en arc", "Ponti ad arco", "アーチ橋", "아치교", "Mosty łukowe", "Pontes em arco", "Арочные мосты"
        },
        ["FamilyViaduct"] = new[]
        {
            "Viaducts", "高架桥", "高架橋", "Viadukte", "Viaductos", "Viaducs", "Viadotti", "高架橋", "고가교", "Wiadukty", "Viadutos", "Виадуки"
        },
        ["FamilyCovered"] = new[]
        {
            "Covered bridges", "廊桥", "廊橋", "Gedeckte Brücken", "Puentes cubiertos", "Ponts couverts", "Ponti coperti", "屋根付き橋", "지붕 다리", "Mosty kryte", "Pontes cobertas", "Крытые мосты"
        },
        ["FamilyBascule"] = new[]
        {
            "Bascule bridges", "开合桥", "開合橋", "Klappbrücken", "Puentes basculantes", "Ponts basculants", "Ponti basculanti", "跳ね橋", "도개교", "Mosty zwodzone", "Pontes basculantes", "Раскрывающиеся мосты"
        },
        ["FamilyQuay"] = new[]
        {
            "Quays", "埠头", "碼頭區", "Kais", "Atracaderos", "Quais", "Banchine", "岸壁", "방파제", "Keje", "Cais", "Набережные"
        },
        ["FamilyPier"] = new[]
        {
            "Piers", "码头", "碼頭", "Piers", "Muelles", "Quais de plaisance et de service", "Moli", "埠頭", "부두", "Mola", "Píeres", "Причалы"
        },
        ["FamilyDam"] = new[]
        {
            "Dams", "水坝", "水壩", "Staudämme", "Presas", "Barrages", "Dighe", "ダム", "댐", "Zapory", "Barragens", "Плотины"
        },
        ["FamilySwing"] = new[]
        {
            "Swing bridges", "平旋桥", "平旋橋", "Drehbrücken", "Puentes giratorios", "Ponts tournants", "Ponti girevoli", "旋回橋", "선회교", "Mosty obrotowe", "Pontes giratórias", "Поворотные мосты"
        },
        ["FamilyLift"] = new[]
        {
            "Lift bridges", "升降桥", "升降橋", "Hubbrücken", "Puentes elevadizos", "Ponts levants", "Ponti sollevabili", "昇開橋", "승개교", "Mosty podnoszone", "Pontes levadiças", "Подъёмные мосты"
        },
        ["AllTypes"] = new[]
        {
            "All network types", "全部道路类型", "全部道路類型", "Alle Netztypen", "Todos los tipos de vía", "Tous les types de réseau", "Tutti i tipi di rete", "すべての道路・軌道", "모든 네트워크 유형", "Wszystkie typy sieci", "Todos os tipos de via", "Все типы сетей"
        },
        ["TypeRoad"] = new[]
        {
            "Roads", "普通道路", "一般道路", "Straßen", "Carreteras", "Routes", "Strade", "一般道路", "일반 도로", "Drogi", "Ruas", "Дороги"
        },
        ["TypeHighway"] = new[]
        {
            "Highways", "高速公路", "高速公路", "Autobahnen", "Autopistas", "Autoroutes", "Autostrade", "高速道路", "고속도로", "Autostrady", "Rodovias", "Автомагистрали"
        },
        ["TypePublicTransport"] = new[]
        {
            "Public transport roads", "公共交通道路", "公共運輸道路", "ÖPNV-Straßen", "Vías de transporte público", "Routes de transport public", "Strade per trasporto pubblico", "公共交通専用道路", "대중교통 도로", "Drogi transportu publicznego", "Vias de transporte público", "Дороги общественного транспорта"
        },
        ["TypePedestrian"] = new[]
        {
            "Pedestrian paths", "人行道", "人行道", "Fußwege", "Caminos peatonales", "Chemins piétons", "Percorsi pedonali", "歩道", "보행자 도로", "Ścieżki piesze", "Caminhos de pedestres", "Пешеходные дорожки"
        },
        ["TypeTrain"] = new[]
        {
            "Railways", "铁路", "鐵路", "Eisenbahnen", "Ferrocarriles", "Voies ferrées", "Ferrovie", "鉄道", "철도", "Kolej", "Ferrovias", "Железные дороги"
        },
        ["TypeSubway"] = new[]
        {
            "Subway tracks", "地铁", "捷運", "U-Bahn-Gleise", "Vías de metro", "Voies de métro", "Binari metro", "地下鉄", "지하철", "Tory metra", "Trilhos de metrô", "Пути метро"
        },
        ["TypeTram"] = new[]
        {
            "Tram tracks", "有轨电车", "有軌電車", "Straßenbahngleise", "Vías de tranvía", "Voies de tramway", "Binari del tram", "路面電車", "트램", "Tory tramwajowe", "Trilhos de bonde", "Трамвайные пути"
        },
        ["NoMatches"] = new[]
        {
            "No matching results", "没有匹配的结果", "沒有符合的結果", "Keine passenden Ergebnisse", "No hay resultados", "Aucun résultat", "Nessun risultato", "一致する結果がありません", "일치하는 결과 없음", "Brak wyników", "Nenhum resultado", "Нет подходящих результатов"
        },
        ["AllModes"] = new[]
        {
            "Single and double deck", "全部层数", "全部層數", "Alle Ebenen", "Todos los niveles", "Tous les niveaux", "Tutti i livelli", "すべての階層", "모든 층수", "Wszystkie poziomy", "Todos os níveis", "Все уровни"
        },
        ["AllStatuses"] = new[]
        {
            "All availability", "全部可用状态", "全部可用狀態", "Alle Verfügbarkeiten", "Cualquier disponibilidad", "Toutes les disponibilités", "Qualsiasi disponibilità", "すべての利用状態", "모든 사용 가능 상태", "Dowolna dostępność", "Qualquer disponibilidade", "Любая доступность"
        },
        ["Available"] = new[]
        {
            "Available", "可用", "可用", "Verfügbar", "Disponible", "Disponible", "Disponibile", "利用可能", "사용 가능", "Dostępne", "Disponível", "Доступно"
        },
        ["Unavailable"] = new[]
        {
            "Unavailable", "不可用", "不可用", "Nicht verfügbar", "No disponible", "Indisponible", "Non disponibile", "利用不可", "사용 불가", "Niedostępne", "Indisponível", "Недоступно"
        },
        ["AllStyles"] = new[]
        {
            "All bridge styles", "全部桥梁类型", "全部橋梁類型", "Alle Brückentypen", "Todos los tipos de puente", "Tous les types de pont", "Tutti i tipi di ponte", "すべての橋の種類", "모든 교량 유형", "Wszystkie typy mostów", "Todos os tipos de ponte", "Все типы мостов"
        },
        ["CreateTab"] = new[]
        {
            "Create bridge",
            "创建桥梁",
            "建立橋梁",
            "Brücke erstellen",
            "Crear puente",
            "Créer un pont",
            "Crea ponte",
            "橋を作成",
            "교량 생성",
            "Utwórz most",
            "Criar ponte",
            "Создать мост"
        },
        ["ManageTab"] = new[]
        {
            "Manage bridges",
            "管理桥梁",
            "管理橋梁",
            "Brücken verwalten",
            "Gestionar puentes",
            "Gérer les ponts",
            "Gestisci ponti",
            "橋を管理",
            "교량 관리",
            "Zarządzaj mostami",
            "Gerenciar pontes",
            "Управление мостами"
        },
        ["Refresh"] = new[]
        {
            "Refresh",
            "刷新",
            "重新整理",
            "Aktualisieren",
            "Actualizar",
            "Actualiser",
            "Aggiorna",
            "更新",
            "새로 고침",
            "Odśwież",
            "Atualizar",
            "Обновить"
        },
        ["Close"] = new[]
        {
            "Close",
            "关闭",
            "關閉",
            "Schließen",
            "Cerrar",
            "Fermer",
            "Chiudi",
            "閉じる",
            "닫기",
            "Zamknij",
            "Fechar",
            "Закрыть"
        },
        ["NetworkPicker"] = new[]
        {
            "Road or track selection",
            "道路或轨道选择",
            "道路或軌道選擇",
            "Straße oder Gleis wählen",
            "Seleccionar carretera o vía",
            "Choisir une route ou voie ferrée",
            "Seleziona strada o binario",
            "道路・軌道を選択",
            "도로 또는 선로 선택",
            "Wybór drogi lub toru",
            "Selecionar via ou trilho",
            "Выбор дороги или путей"
        },
        ["UpperPicker"] = new[]
        {
            "Upper road or track",
            "上层道路或轨道",
            "上層道路或軌道",
            "Obere Straße oder Gleis",
            "Carretera o vía superior",
            "Route ou voie supérieure",
            "Strada o binario superiore",
            "上層の道路・軌道",
            "상층 도로 또는 선로",
            "Górna droga lub tor",
            "Via ou trilho superior",
            "Верхняя дорога или пути"
        },
        ["LowerPicker"] = new[]
        {
            "Lower road or track",
            "下层道路或轨道",
            "下層道路或軌道",
            "Untere Straße oder Gleis",
            "Carretera o vía inferior",
            "Route ou voie inférieure",
            "Strada o binario inferiore",
            "下層の道路・軌道",
            "하층 도로 또는 선로",
            "Dolna droga lub tor",
            "Via ou trilho inferior",
            "Нижняя дорога или пути"
        },
        ["NoNetworks"] = new[]
        {
            "No roads or tracks available",
            "未发现可用道路或轨道",
            "未發現可用道路或軌道",
            "Keine Straßen oder Gleise verfügbar",
            "No hay carreteras ni vías disponibles",
            "Aucune route ni voie disponible",
            "Nessuna strada o binario disponibile",
            "利用可能な道路・軌道がありません",
            "사용 가능한 도로나 선로가 없습니다",
            "Brak dostępnych dróg i torów",
            "Nenhuma via ou trilho disponível",
            "Нет доступных дорог или путей"
        },
        ["NoLowerNetworks"] = new[]
        {
            "No lower networks available",
            "未发现可用下层网络",
            "未發現可用下層路網",
            "Keine unteren Netze verfügbar",
            "No hay redes inferiores disponibles",
            "Aucun réseau inférieur disponible",
            "Nessuna rete inferiore disponibile",
            "利用可能な下層ネットワークがありません",
            "사용 가능한 하층 네트워크가 없습니다",
            "Brak dostępnych dolnych sieci",
            "Nenhuma rede inferior disponível",
            "Нет доступных нижних сетей"
        },
        ["SingleDeck"] = new[]
        {
            "Single deck",
            "单层",
            "單層",
            "Eine Ebene",
            "Un nivel",
            "Un niveau",
            "Un livello",
            "単層",
            "단층",
            "Jeden poziom",
            "Um nível",
            "Один ярус"
        },
        ["DoubleDeck"] = new[]
        {
            "Double deck",
            "双层",
            "雙層",
            "Zwei Ebenen",
            "Dos niveles",
            "Deux niveaux",
            "Due livelli",
            "二層",
            "복층",
            "Dwa poziomy",
            "Dois níveis",
            "Два яруса"
        },
        ["NoStyles"] = new[]
        {
            "No bridge prototypes available",
            "没有可用的桥梁原型",
            "沒有可用的橋梁原型",
            "Keine Brückenvorlagen verfügbar",
            "No hay prototipos de puente disponibles",
            "Aucun modèle de pont disponible",
            "Nessun prototipo di ponte disponibile",
            "利用可能な橋の原型がありません",
            "사용 가능한 교량 원형이 없습니다",
            "Brak dostępnych pierwowzorów mostów",
            "Nenhum protótipo de ponte disponível",
            "Нет доступных прототипов мостов"
        },
        ["DisplayName"] = new[]
        {
            "Bridge name",
            "桥梁名称",
            "橋梁名稱",
            "Brückenname",
            "Nombre del puente",
            "Nom du pont",
            "Nome del ponte",
            "橋の名前",
            "교량 이름",
            "Nazwa mostu",
            "Nome da ponte",
            "Название моста"
        },
        ["Create"] = new[]
        {
            "Create",
            "创建",
            "建立",
            "Erstellen",
            "Crear",
            "Créer",
            "Crea",
            "作成",
            "생성",
            "Utwórz",
            "Criar",
            "Создать"
        },
        ["CreateBuild"] = new[]
        {
            "Create and build",
            "创建并建造",
            "建立並建造",
            "Erstellen und bauen",
            "Crear y construir",
            "Créer et construire",
            "Crea e costruisci",
            "作成して建設",
            "생성 및 건설",
            "Utwórz i buduj",
            "Criar e construir",
            "Создать и построить"
        },
        ["SingleBridge"] = new[]
        {
            "Single-deck bridge",
            "单层桥梁",
            "單層橋梁",
            "Einstöckige Brücke",
            "Puente de un nivel",
            "Pont à un niveau",
            "Ponte a un livello",
            "単層橋",
            "단층 교량",
            "Most jednopoziomowy",
            "Ponte de um nível",
            "Одноярусный мост"
        },
        ["DoubleBridge"] = new[]
        {
            "Double-deck bridge",
            "双层桥梁",
            "雙層橋梁",
            "Doppelstockbrücke",
            "Puente de dos niveles",
            "Pont à deux niveaux",
            "Ponte a due livelli",
            "二層橋",
            "복층 교량",
            "Most dwupoziomowy",
            "Ponte de dois níveis",
            "Двухъярусный мост"
        },
        ["NoBridges"] = new[]
        {
            "No bridges created yet",
            "尚未创建桥梁",
            "尚未建立橋梁",
            "Noch keine Brücken erstellt",
            "Aún no se han creado puentes",
            "Aucun pont créé",
            "Nessun ponte ancora creato",
            "作成済みの橋はありません",
            "생성된 교량이 없습니다",
            "Nie utworzono jeszcze mostów",
            "Nenhuma ponte criada",
            "Мосты ещё не созданы"
        },
        ["PrefabId"] = new[]
        {
            "Prefab unique identifier",
            "Prefab 唯一标识符",
            "Prefab 唯一識別碼",
            "Eindeutige Prefab-Kennung",
            "Identificador único del prefab",
            "Identifiant unique du prefab",
            "Identificatore univoco del prefab",
            "Prefab の一意識別子",
            "프리팹 고유 식별자",
            "Unikalny identyfikator prefabu",
            "Identificador único do prefab",
            "Уникальный идентификатор prefab"
        },
        ["RenameNote"] = new[]
        {
            "Renaming changes only the display name; the UUID and bridge structure stay unchanged.",
            "更名只修改注册名称；UUID 和桥梁构造保持不变。",
            "更名只修改註冊名稱；UUID 和橋梁構造保持不變。",
            "Umbenennen ändert nur den Anzeigenamen, nicht UUID oder Brückenkonstruktion.",
            "Cambiar el nombre no modifica el UUID ni la estructura del puente.",
            "Le renommage ne modifie que le nom affiché, pas l’UUID ni la structure du pont.",
            "La rinomina cambia solo il nome visualizzato, non l’UUID o la struttura del ponte.",
            "名前の変更は表示名のみです。UUID と橋の構造は変わりません。",
            "이름을 바꿔도 UUID와 교량 구조는 변경되지 않습니다.",
            "Zmiana nazwy nie zmienia UUID ani konstrukcji mostu.",
            "Renomear altera apenas o nome exibido, não o UUID nem a estrutura da ponte.",
            "Переименование не изменяет UUID и конструкцию моста."
        },
        ["Build"] = new[]
        {
            "Build",
            "建造",
            "建造",
            "Bauen",
            "Construir",
            "Construire",
            "Costruisci",
            "建設",
            "건설",
            "Buduj",
            "Construir",
            "Построить"
        },
        ["Rename"] = new[]
        {
            "Rename",
            "改名",
            "更名",
            "Umbenennen",
            "Renombrar",
            "Renommer",
            "Rinomina",
            "名前を変更",
            "이름 변경",
            "Zmień nazwę",
            "Renomear",
            "Переименовать"
        },
        ["Delete"] = new[]
        {
            "Delete",
            "删除",
            "刪除",
            "Löschen",
            "Eliminar",
            "Supprimer",
            "Elimina",
            "削除",
            "삭제",
            "Usuń",
            "Excluir",
            "Удалить"
        },
        ["Cancel"] = new[]
        {
            "Cancel",
            "取消",
            "取消",
            "Abbrechen",
            "Cancelar",
            "Annuler",
            "Annulla",
            "キャンセル",
            "취소",
            "Anuluj",
            "Cancelar",
            "Отмена"
        },
        ["SelectBridge"] = new[]
        {
            "Select a created bridge",
            "选择一座已创建桥梁",
            "選擇一座已建立橋梁",
            "Eine erstellte Brücke wählen",
            "Selecciona un puente creado",
            "Sélectionnez un pont créé",
            "Seleziona un ponte creato",
            "作成済みの橋を選択",
            "생성된 교량을 선택하세요",
            "Wybierz utworzony most",
            "Selecione uma ponte criada",
            "Выберите созданный мост"
        },
        ["Bridge"] = new[]
        {
            "Bridge",
            "桥梁",
            "橋梁",
            "Brücke",
            "Puente",
            "Pont",
            "Ponte",
            "橋",
            "교량",
            "Most",
            "Ponte",
            "Мост"
        },
        ["Network"] = new[]
        {
            "Network",
            "路网",
            "路網",
            "Netz",
            "Red",
            "Réseau",
            "Rete",
            "ネットワーク",
            "네트워크",
            "Sieć",
            "Rede",
            "Сеть"
        },
        ["PreviewAlt"] = new[]
        {
            "Isometric 3D model of the generated bridge",
            "生成桥梁的正等轴测三维模型",
            "生成橋梁的正等軸測三維模型",
            "Isometrisches 3D-Modell der erstellten Brücke",
            "Modelo 3D isométrico del puente generado",
            "Modèle 3D isométrique du pont généré",
            "Modello 3D isometrico del ponte generato",
            "生成した橋の等角投影 3D モデル",
            "생성된 교량의 등각 투영 3D 모델",
            "Izometryczny model 3D utworzonego mostu",
            "Modelo 3D isométrico da ponte gerada",
            "Изометрическая 3D-модель созданного моста"
        },
        ["PreviewSelect"] = new[]
        {
            "Select a road or track and a bridge style for a 3D preview",
            "选择道路或轨道及桥型以生成 3D 预览",
            "選擇道路或軌道及橋型以生成 3D 預覽",
            "Für die 3D-Vorschau ein Netz und einen Brückentyp wählen",
            "Selecciona una red y un tipo de puente para la vista 3D",
            "Choisissez un réseau et un type de pont pour l’aperçu 3D",
            "Seleziona una rete e un tipo di ponte per l’anteprima 3D",
            "道路・軌道と橋の種類を選択すると 3D プレビューを表示します",
            "도로 또는 선로와 교량 유형을 선택하면 3D 미리보기가 표시됩니다",
            "Wybierz sieć i typ mostu, aby zobaczyć podgląd 3D",
            "Selecione uma rede e um tipo de ponte para a prévia 3D",
            "Выберите сеть и тип моста для 3D-просмотра"
        },
        ["PreviewImageFailed"] = new[]
        {
            "Preview image failed to load. Select the bridge style again.",
            "预览图像加载失败，请重新选择桥型。",
            "預覽圖像載入失敗，請重新選擇橋型。",
            "Vorschaubild konnte nicht geladen werden. Brückentyp erneut wählen.",
            "No se pudo cargar la vista previa. Vuelve a seleccionar el puente.",
            "Échec du chargement de l’image. Resélectionnez le type de pont.",
            "Impossibile caricare l’anteprima. Seleziona di nuovo il tipo di ponte.",
            "プレビュー画像の読み込みに失敗しました。橋の種類を選び直してください。",
            "미리보기 이미지 로드 실패. 교량 유형을 다시 선택하세요.",
            "Nie udało się wczytać podglądu. Wybierz typ mostu ponownie.",
            "Falha ao carregar a prévia. Selecione o tipo de ponte novamente.",
            "Не удалось загрузить изображение. Выберите тип моста заново."
        },
        ["PreviewDisplaying"] = new[]
        {
            "Displaying preview…",
            "正在显示预览图像…",
            "正在顯示預覽圖像…",
            "Vorschau wird angezeigt…",
            "Mostrando vista previa…",
            "Affichage de l’aperçu…",
            "Visualizzazione anteprima…",
            "プレビューを表示中…",
            "미리보기 표시 중…",
            "Wyświetlanie podglądu…",
            "Exibindo prévia…",
            "Отображение предпросмотра…"
        },
        ["PreviewPreparing"] = new[]
        {
            "Preparing temporary bridge model…",
            "正在准备临时桥梁模型…",
            "正在準備臨時橋梁模型…",
            "Temporäres Brückenmodell wird vorbereitet…",
            "Preparando modelo temporal del puente…",
            "Préparation du modèle temporaire du pont…",
            "Preparazione del modello temporaneo…",
            "一時的な橋モデルを準備中…",
            "임시 교량 모델 준비 중…",
            "Przygotowywanie tymczasowego modelu mostu…",
            "Preparando modelo temporário da ponte…",
            "Подготовка временной модели моста…"
        },
        ["PreviewBuilding"] = new[]
        {
            "Generating temporary bridge model…",
            "正在生成临时桥梁模型…",
            "正在生成臨時橋梁模型…",
            "Temporäres Brückenmodell wird erstellt…",
            "Generando modelo temporal del puente…",
            "Création du modèle temporaire du pont…",
            "Generazione del modello temporaneo…",
            "一時的な橋モデルを生成中…",
            "임시 교량 모델 생성 중…",
            "Tworzenie tymczasowego modelu mostu…",
            "Gerando modelo temporário da ponte…",
            "Создание временной модели моста…"
        },
        ["PreviewReady"] = new[]
        {
            "Isometric 3D preview",
            "正等轴测 3D 预览",
            "正等軸測 3D 預覽",
            "Isometrische 3D-Vorschau",
            "Vista 3D isométrica",
            "Aperçu 3D isométrique",
            "Anteprima 3D isometrica",
            "等角投影 3D プレビュー",
            "등각 투영 3D 미리보기",
            "Izometryczny podgląd 3D",
            "Prévia 3D isométrica",
            "Изометрический 3D-просмотр"
        },
        ["BaseGame"] = new[]
        {
            "Base game",
            "基础版游戏",
            "基礎版遊戲",
            "Grundspiel",
            "Juego base",
            "Jeu de base",
            "Gioco base",
            "ベースゲーム",
            "기본 게임",
            "Gra podstawowa",
            "Jogo base",
            "Базовая игра"
        },
        ["SourceMod"] = new[]
        {
            "Mod: {0}",
            "模组：{0}",
            "模組：{0}",
            "Mod: {0}",
            "Mod: {0}",
            "Mod : {0}",
            "Mod: {0}",
            "Mod: {0}",
            "모드: {0}",
            "Mod: {0}",
            "Mod: {0}",
            "Мод: {0}"
        },
        ["SourceModNameUnavailable"] = new[]
        {
            "Mod name unavailable",
            "模组名称不可用",
            "模組名稱無法取得",
            "Mod-Name nicht verfügbar",
            "Nombre del mod no disponible",
            "Nom du mod indisponible",
            "Nome della mod non disponibile",
            "Mod名を取得できません",
            "모드 이름을 확인할 수 없음",
            "Nazwa moda niedostępna",
            "Nome do mod indisponível",
            "Название мода недоступно"
        },
        ["SourceDlc"] = new[]
        {
            "DLC: {0}",
            "DLC：{0}",
            "DLC：{0}",
            "DLC: {0}",
            "DLC: {0}",
            "DLC : {0}",
            "DLC: {0}",
            "DLC: {0}",
            "DLC: {0}",
            "DLC: {0}",
            "DLC: {0}",
            "DLC: {0}"
        },
        ["SourcePack"] = new[]
        {
            "DLC / asset pack: {0}",
            "DLC／资产包：{0}",
            "DLC／資產包：{0}",
            "DLC / Asset-Paket: {0}",
            "DLC / paquete de recursos: {0}",
            "DLC / pack d’objets : {0}",
            "DLC / pacchetto di risorse: {0}",
            "DLC / アセットパック: {0}",
            "DLC / 에셋 팩: {0}",
            "DLC / pakiet zasobów: {0}",
            "DLC / pacote de recursos: {0}",
            "DLC / набор ресурсов: {0}"
        },
        ["SourceContent"] = new[]
        {
            "Content: {0}",
            "内容：{0}",
            "內容：{0}",
            "Inhalt: {0}",
            "Contenido: {0}",
            "Contenu : {0}",
            "Contenuto: {0}",
            "コンテンツ: {0}",
            "콘텐츠: {0}",
            "Zawartość: {0}",
            "Conteúdo: {0}",
            "Контент: {0}"
        },
        ["SourceUnreadable"] = new[]
        {
            "Content prerequisite unavailable",
            "无法读取前置内容",
            "無法讀取前置內容",
            "Inhaltsvoraussetzung nicht lesbar",
            "Requisito de contenido no disponible",
            "Dépendance de contenu inaccessible",
            "Requisito di contenuto non disponibile",
            "必要なコンテンツを読み取れません",
            "필수 콘텐츠를 읽을 수 없습니다",
            "Wymagana zawartość niedostępna",
            "Pré-requisito de conteúdo indisponível",
            "Не удалось прочитать зависимости"
        },
        ["Scanning"] = new[]
        {
            "Reading networks and bridge prototypes…",
            "正在读取路网与桥梁原型…",
            "正在讀取路網與橋梁原型…",
            "Netze und Brückenvorlagen werden gelesen…",
            "Leyendo redes y prototipos de puentes…",
            "Lecture des réseaux et modèles de pont…",
            "Lettura delle reti e dei prototipi di ponte…",
            "ネットワークと橋の原型を読み込み中…",
            "네트워크 및 교량 원형 읽는 중…",
            "Odczytywanie sieci i pierwowzorów mostów…",
            "Lendo redes e protótipos de pontes…",
            "Чтение сетей и прототипов мостов…"
        },
        ["Creating"] = new[]
        {
            "Creating bridge prefab…",
            "正在创建桥梁 Prefab…",
            "正在建立橋梁 Prefab…",
            "Brücken-Prefab wird erstellt…",
            "Creando prefab del puente…",
            "Création du prefab du pont…",
            "Creazione del prefab del ponte…",
            "橋の Prefab を作成中…",
            "교량 프리팹 생성 중…",
            "Tworzenie prefabu mostu…",
            "Criando prefab da ponte…",
            "Создание prefab моста…"
        },
        ["Activating"] = new[]
        {
            "Activating bridge construction…",
            "正在激活桥梁建造工具…",
            "正在啟用橋梁建造工具…",
            "Brückenbau wird aktiviert…",
            "Activando construcción de puentes…",
            "Activation de la construction du pont…",
            "Attivazione della costruzione del ponte…",
            "橋の建設ツールを起動中…",
            "교량 건설 도구 활성화 중…",
            "Aktywowanie budowy mostu…",
            "Ativando construção da ponte…",
            "Включение инструмента строительства…"
        },
        ["Renaming"] = new[]
        {
            "Updating display name…",
            "正在更新显示名称…",
            "正在更新顯示名稱…",
            "Anzeigename wird aktualisiert…",
            "Actualizando nombre…",
            "Mise à jour du nom affiché…",
            "Aggiornamento del nome visualizzato…",
            "表示名を更新中…",
            "표시 이름 업데이트 중…",
            "Aktualizowanie nazwy…",
            "Atualizando nome exibido…",
            "Обновление названия…"
        },
        ["Deleting"] = new[]
        {
            "Deleting bridge…",
            "正在删除桥梁…",
            "正在刪除橋梁…",
            "Brücke wird gelöscht…",
            "Eliminando puente…",
            "Suppression du pont…",
            "Eliminazione del ponte…",
            "橋を削除中…",
            "교량 삭제 중…",
            "Usuwanie mostu…",
            "Excluindo ponte…",
            "Удаление моста…"
        },
        ["DeleteMissing"] = new[]
        {
            "Deletion failed: no bridge is registered for this UUID.",
            "删除失败：找不到该 UUID 对应的桥梁。",
            "刪除失敗：找不到該 UUID 對應的橋梁。",
            "Löschen fehlgeschlagen: Keine Brücke mit dieser UUID registriert.",
            "Error al eliminar: no hay puente registrado con este UUID.",
            "Suppression impossible : aucun pont enregistré avec cet UUID.",
            "Eliminazione fallita: nessun ponte registrato con questo UUID.",
            "削除失敗：この UUID に対応する橋が登録されていません。",
            "삭제 실패: 이 UUID로 등록된 교량이 없습니다.",
            "Usuwanie nie powiodło się: brak mostu o tym UUID.",
            "Falha ao excluir: nenhum registro para este UUID.",
            "Ошибка удаления: мост с таким UUID не зарегистрирован."
        },
        ["ConfirmDelete"] = new[]
        {
            "Delete “{0}” and every placed instance in the map? The bridge structure cannot be recovered. Other saves that use this bridge may report it missing.",
            "删除“{0}”及地图中使用它建造的桥梁？桥梁构造无法恢复。其他使用这座桥的存档可能会提示桥梁资产缺失。",
            "刪除「{0}」及地圖中使用它建造的橋梁？橋梁構造無法復原。其他使用這座橋的存檔可能會提示橋梁資產遺失。",
            "„{0}“ und alle gebauten Exemplare auf der Karte löschen? Die Brückenkonstruktion kann nicht wiederhergestellt werden. In anderen Spielständen, die diese Brücke verwenden, kann sie anschließend fehlen.",
            "¿Eliminar «{0}» y todas sus instancias del mapa? La estructura no se podrá recuperar. El puente podría faltar en otras partidas guardadas que lo usen.",
            "Supprimer « {0} » et tous ses exemplaires sur la carte ? La structure ne pourra pas être restaurée. Ce pont risque de manquer dans les autres sauvegardes qui l’utilisent.",
            "Eliminare «{0}» e tutte le sue istanze sulla mappa? La struttura non sarà recuperabile. Il ponte potrebbe mancare negli altri salvataggi che lo utilizzano.",
            "「{0}」とマップ上のすべての配置を削除しますか？橋の構造は復元できません。この橋を使用する他のセーブデータで、橋のアセットが見つからなくなる場合があります。",
            "“{0}” 및 지도에 배치된 모든 인스턴스를 삭제할까요? 교량 구조는 복구할 수 없습니다. 이 교량을 사용하는 다른 저장 파일에서 교량 에셋이 누락될 수 있습니다.",
            "Usunąć „{0}” i wszystkie jego wystąpienia na mapie? Konstrukcji nie będzie można przywrócić. W innych zapisach gry, które korzystają z tego mostu, może go zabraknąć.",
            "Excluir “{0}” e todas as instâncias no mapa? A estrutura não poderá ser recuperada. A ponte pode ficar indisponível em outros jogos salvos que a utilizam.",
            "Удалить «{0}» и все его экземпляры на карте? Конструкцию нельзя будет восстановить. В других сохранениях, где используется этот мост, он может оказаться недоступен."
        },
        ["DeleteDialogFailed"] = new[]
        {
            "Could not open the confirmation dialog. No bridges were deleted.",
            "无法打开删除确认框，未删除任何桥梁。",
            "無法開啟刪除確認框，未刪除任何橋梁。",
            "Bestätigung nicht verfügbar. Keine Brücken gelöscht.",
            "No se pudo abrir la confirmación. No se eliminó ningún puente.",
            "Impossible d’ouvrir la confirmation. Aucun pont supprimé.",
            "Impossibile aprire la conferma. Nessun ponte eliminato.",
            "確認画面を開けませんでした。橋は削除されていません。",
            "확인 창을 열 수 없습니다. 삭제된 교량은 없습니다.",
            "Nie można otworzyć potwierdzenia. Nie usunięto mostów.",
            "Não foi possível abrir a confirmação. Nenhuma ponte foi excluída.",
            "Не удалось открыть подтверждение. Мосты не удалены."
        },
        ["UiRefreshFailed"] = new[]
        {
            "UI refresh failed. See the BridgeBuilder log.",
            "界面数据刷新失败；请查看 BridgeBuilder 日志。",
            "介面資料重新整理失敗；請查看 BridgeBuilder 日誌。",
            "UI-Aktualisierung fehlgeschlagen. Siehe BridgeBuilder-Protokoll.",
            "Error al actualizar la interfaz. Consulta el registro de BridgeBuilder.",
            "Échec de l’actualisation. Consultez le journal BridgeBuilder.",
            "Aggiornamento interfaccia fallito. Consulta il log di BridgeBuilder.",
            "UI の更新に失敗しました。BridgeBuilder のログを確認してください。",
            "UI 새로 고침 실패. BridgeBuilder 로그를 확인하세요.",
            "Odświeżenie interfejsu nie powiodło się. Sprawdź log BridgeBuilder.",
            "Falha ao atualizar a interface. Consulte o log do BridgeBuilder.",
            "Ошибка обновления интерфейса. См. журнал BridgeBuilder."
        },
        ["PreviewInvalid"] = new[]
        {
            "Selected network or bridge prototype cannot be previewed.",
            "所选路网或桥梁原型不可用于预览。",
            "所選路網或橋梁原型不可用於預覽。",
            "Ausgewähltes Netz oder Brückenvorlage nicht für Vorschau verfügbar.",
            "No se puede previsualizar la red o el prototipo seleccionado.",
            "Aperçu indisponible pour ce réseau ou modèle de pont.",
            "Impossibile visualizzare la rete o il prototipo selezionato.",
            "選択したネットワークまたは橋の原型はプレビューできません。",
            "선택한 네트워크 또는 교량 원형을 미리 볼 수 없습니다.",
            "Nie można wyświetlić podglądu wybranej sieci lub mostu.",
            "Não é possível pré-visualizar a rede ou protótipo selecionado.",
            "Предпросмотр выбранной сети или прототипа недоступен."
        },
        ["PreviewBuildFailed"] = new[]
        {
            "Temporary bridge generation failed. See the mod log.",
            "临时桥梁生成失败，请查看模组日志。",
            "臨時橋梁生成失敗，請查看模組日誌。",
            "Temporäre Brücke konnte nicht erstellt werden. Siehe Mod-Protokoll.",
            "Error al generar el puente temporal. Consulta el registro del mod.",
            "Échec de création du pont temporaire. Consultez le journal du mod.",
            "Generazione del ponte temporaneo fallita. Consulta il log del mod.",
            "一時的な橋の生成に失敗しました。Mod のログを確認してください。",
            "임시 교량 생성 실패. 모드 로그를 확인하세요.",
            "Nie udało się utworzyć tymczasowego mostu. Sprawdź log moda.",
            "Falha ao gerar ponte temporária. Consulte o log do mod.",
            "Ошибка создания временного моста. См. журнал мода."
        },
        ["PreviewAssemblyFailed"] = new[]
        {
            "Could not assemble the complete preview model. See the mod log.",
            "无法完整组装桥梁预览模型，请查看模组日志。",
            "無法完整組裝橋梁預覽模型，請查看模組日誌。",
            "Vorschaumodell nicht vollständig zusammengesetzt. Siehe Mod-Protokoll.",
            "No se pudo ensamblar la vista previa completa. Consulta el registro.",
            "Assemblage du modèle incomplet. Consultez le journal du mod.",
            "Assemblaggio anteprima incompleto. Consulta il log del mod.",
            "プレビューモデルを完全に組み立てられません。Mod のログを確認してください。",
            "미리보기 모델 조립 실패. 모드 로그를 확인하세요.",
            "Nie udało się złożyć pełnego podglądu. Sprawdź log moda.",
            "Falha ao montar a prévia completa. Consulte o log do mod.",
            "Не удалось собрать модель целиком. См. журнал мода."
        },
        ["PreviewFailed"] = new[]
        {
            "Bridge preview failed. No permanent asset was created.",
            "桥梁预览失败，未创建正式资产。",
            "橋梁預覽失敗，未建立正式資產。",
            "Brückenvorschau fehlgeschlagen. Kein dauerhaftes Asset erstellt.",
            "Error de vista previa. No se creó ningún recurso permanente.",
            "Échec de l’aperçu. Aucun objet permanent créé.",
            "Anteprima fallita. Nessuna risorsa permanente creata.",
            "橋のプレビューに失敗しました。正式なアセットは作成されていません。",
            "교량 미리보기 실패. 정식 에셋은 생성되지 않았습니다.",
            "Podgląd nie powiódł się. Nie utworzono trwałego zasobu.",
            "Falha na prévia. Nenhum recurso permanente foi criado.",
            "Ошибка предпросмотра. Постоянный ресурс не создан."
        },
        ["RenderTimeout"] = new[]
        {
            "Preview camera could not complete HDRP rendering.",
            "预览相机未能完成 HDRP 渲染。",
            "預覽相機未能完成 HDRP 渲染。",
            "Vorschaukamera konnte HDRP-Rendering nicht abschließen.",
            "La cámara no pudo completar el renderizado HDRP.",
            "La caméra n’a pas pu terminer le rendu HDRP.",
            "La camera non ha completato il rendering HDRP.",
            "プレビューカメラが HDRP レンダリングを完了できませんでした。",
            "미리보기 카메라가 HDRP 렌더링을 완료하지 못했습니다.",
            "Kamera podglądu nie ukończyła renderowania HDRP.",
            "A câmera de prévia não concluiu a renderização HDRP.",
            "Камера предпросмотра не завершила рендеринг HDRP."
        },
        ["RenderFailed"] = new[]
        {
            "Bridge mesh rendering failed.",
            "桥梁网格渲染失败。",
            "橋梁網格渲染失敗。",
            "Rendern des Brücken-Meshes fehlgeschlagen.",
            "Error al renderizar la malla del puente.",
            "Échec du rendu du maillage du pont.",
            "Rendering della mesh del ponte fallito.",
            "橋のメッシュのレンダリングに失敗しました。",
            "교량 메시 렌더링 실패.",
            "Renderowanie siatki mostu nie powiodło się.",
            "Falha ao renderizar a malha da ponte.",
            "Ошибка рендеринга сетки моста."
        },
        ["UpperUnavailable"] = new[]
        {
            "Creation failed: selected upper network is unavailable.",
            "创建失败：所选上层道路或轨道已不可用。",
            "建立失敗：所選上層道路或軌道已不可用。",
            "Erstellen fehlgeschlagen: Oberes Netz nicht verfügbar.",
            "Error al crear: la red superior no está disponible.",
            "Création impossible : réseau supérieur indisponible.",
            "Creazione fallita: rete superiore non disponibile.",
            "作成失敗：選択した上層ネットワークが利用できません。",
            "생성 실패: 선택한 상층 네트워크를 사용할 수 없습니다.",
            "Tworzenie nie powiodło się: górna sieć niedostępna.",
            "Falha ao criar: rede superior indisponível.",
            "Ошибка создания: верхняя сеть недоступна."
        },
        ["ExportStateUnavailable"] = new[]
        {
            "Could not read export-state.tsv. No bridge was changed. See the Bridge Builder log.",
            "无法读取 export-state.tsv。桥梁未更改，请查看 Bridge Builder 日志。",
            "無法讀取 export-state.tsv。橋梁未變更，請查看 Bridge Builder 記錄。",
            "Die Datei export-state.tsv konnte nicht gelesen werden. Keine Brücke wurde geändert. Siehe Bridge-Builder-Protokoll.",
            "No se pudo leer export-state.tsv. No se ha modificado ningún puente. Consulta el registro de Bridge Builder.",
            "Impossible de lire export-state.tsv. Aucun pont n’a été modifié. Consultez le journal de Bridge Builder.",
            "Impossibile leggere export-state.tsv. Nessun ponte è stato modificato. Consulta il registro di Bridge Builder.",
            "export-state.tsv を読み取れませんでした。橋は変更されていません。Bridge Builder のログを確認してください。",
            "export-state.tsv 파일을 읽을 수 없습니다. 변경된 교량은 없습니다. Bridge Builder 로그를 확인하세요.",
            "Nie można odczytać pliku export-state.tsv. Nie zmieniono żadnego mostu. Sprawdź dziennik Bridge Builder.",
            "Não foi possível ler export-state.tsv. Nenhuma ponte foi alterada. Consulte o registro do Bridge Builder.",
            "Не удалось прочитать файл export-state.tsv. Мосты не изменены. См. журнал Bridge Builder."
        },
        ["CreatedActive"] = new[]
        {
            "Created “{0}” and entered build mode.",
            "已创建“{0}”，并进入建造模式。",
            "已建立「{0}」，並進入建造模式。",
            "„{0}“ erstellt und Baumodus aktiviert.",
            "«{0}» creado; modo construcción activado.",
            "« {0} » créé, mode construction activé.",
            "«{0}» creato, modalità costruzione attivata.",
            "「{0}」を作成し、建設モードに入りました。",
            "“{0}” 생성 후 건설 모드 진입.",
            "Utworzono „{0}” i włączono budowanie.",
            "“{0}” criada e modo de construção ativado.",
            "«{0}» создан, включён режим строительства."
        },
        ["CreatedManage"] = new[]
        {
            "Created “{0}”. Build it from Manage bridges.",
            "已创建“{0}”，请从管理页建造。",
            "已建立「{0}」，請從管理頁建造。",
            "„{0}“ erstellt. Über die Verwaltung bauen.",
            "«{0}» creado. Constrúyelo desde Gestionar puentes.",
            "« {0} » créé. Construisez-le depuis la gestion.",
            "«{0}» creato. Costruiscilo dalla gestione ponti.",
            "「{0}」を作成しました。管理画面から建設してください。",
            "“{0}” 생성됨. 관리 화면에서 건설하세요.",
            "Utworzono „{0}”. Buduj z panelu zarządzania.",
            "“{0}” criada. Construa pelo gerenciamento.",
            "«{0}» создан. Стройте через управление мостами."
        },
        ["AssetMetadataFailed"] = new[]
        {
            "Could not save metadata for bridge {0}. Creation did not complete.",
            "无法保存桥梁 {0} 的资产元数据，创建未完成。",
            "無法儲存橋梁 {0} 的資產中繼資料，建立未完成。",
            "Die Metadaten der Brücke {0} konnten nicht gespeichert werden. Die Erstellung wurde nicht abgeschlossen.",
            "No se pudieron guardar los metadatos del puente {0}. La creación no se completó.",
            "Impossible d’enregistrer les métadonnées du pont {0}. La création n’est pas terminée.",
            "Impossibile salvare i metadati del ponte {0}. Creazione non completata.",
            "橋 {0} のメタデータを保存できませんでした。作成は完了していません。",
            "교량 {0}의 메타데이터를 저장하지 못했습니다. 생성이 완료되지 않았습니다.",
            "Nie zapisano metadanych mostu {0}. Tworzenie nie zostało ukończone.",
            "Não foi possível salvar os metadados da ponte {0}. A criação não foi concluída.",
            "Не удалось сохранить метаданные моста {0}. Создание не завершено."
        },
        ["ActivateInvalid"] = new[]
        {
            "Activation failed: invalid or unregistered bridge UUID.",
            "激活失败：无效或未注册的桥梁 UUID。",
            "啟用失敗：無效或未註冊的橋梁 UUID。",
            "Aktivierung fehlgeschlagen: Ungültige oder unregistrierte UUID.",
            "Error al activar: UUID inválido o no registrado.",
            "Activation impossible : UUID invalide ou non enregistré.",
            "Attivazione fallita: UUID non valido o non registrato.",
            "起動失敗：橋の UUID が無効または未登録です。",
            "활성화 실패: UUID가 잘못되었거나 미등록 상태입니다.",
            "Aktywacja nie powiodła się: nieprawidłowy lub niezarejestrowany UUID.",
            "Falha ao ativar: UUID inválido ou não registrado.",
            "Ошибка активации: UUID неверен или не зарегистрирован."
        },
        ["Activated"] = new[]
        {
            "Bridge build mode activated.",
            "已进入桥梁建造模式。",
            "已進入橋梁建造模式。",
            "Brückenbaumodus aktiviert.",
            "Modo de construcción de puentes activado.",
            "Mode construction de pont activé.",
            "Modalità costruzione ponte attivata.",
            "橋の建設モードに入りました。",
            "교량 건설 모드로 진입했습니다.",
            "Włączono tryb budowania mostu.",
            "Modo de construção de ponte ativado.",
            "Включён режим строительства моста."
        },
        ["ActivateNotReady"] = new[]
        {
            "Activation failed: the bridge’s runtime or unlock data is not ready. See the Bridge Builder log.",
            "激活失败：桥梁运行数据或解锁数据尚未就绪。请查看 Bridge Builder 日志。",
            "啟用失敗：橋梁執行資料或解鎖資料尚未就緒。請查看 Bridge Builder 日誌。",
            "Aktivierung fehlgeschlagen: Laufzeit- oder Freischaltdaten der Brücke sind nicht bereit. Siehe Bridge-Builder-Protokoll.",
            "Error al activar: los datos de ejecución o desbloqueo del puente no están listos. Consulta el registro de Bridge Builder.",
            "Activation impossible : les données du pont ou de déblocage ne sont pas prêtes. Consultez le journal de Bridge Builder.",
            "Attivazione fallita: i dati del ponte o di sblocco non sono pronti. Consulta il registro di Bridge Builder.",
            "有効化失敗：橋の実行時データまたはアンロックデータの準備ができていません。Bridge Builder のログを確認してください。",
            "활성화 실패: 교량 실행 데이터 또는 잠금 해제 데이터가 준비되지 않았습니다. Bridge Builder 로그를 확인하세요.",
            "Aktywacja nie powiodła się: dane mostu lub odblokowania nie są gotowe. Sprawdź dziennik Bridge Builder.",
            "Falha ao ativar: os dados do ponte ou de desbloqueio não estão prontos. Consulte o log do Bridge Builder.",
            "Ошибка активации: данные моста или разблокировки не готовы. См. журнал Bridge Builder."
        },
        ["ActivateToolFailed"] = new[]
        {
            "Activation failed: the game could not start the bridge construction tool. See the Bridge Builder log.",
            "激活失败：游戏无法启用桥梁建造工具。请查看 Bridge Builder 日志。",
            "啟用失敗：遊戲無法啟用橋梁建造工具。請查看 Bridge Builder 日誌。",
            "Aktivierung fehlgeschlagen: Das Brückenbauwerkzeug konnte nicht gestartet werden. Siehe Bridge-Builder-Protokoll.",
            "Error al activar: el juego no pudo iniciar la herramienta de construcción de puentes. Consulta el registro de Bridge Builder.",
            "Activation impossible : le jeu ne peut pas lancer l’outil de construction de ponts. Consultez le journal de Bridge Builder.",
            "Attivazione fallita: impossibile avviare lo strumento di costruzione dei ponti. Consulta il registro di Bridge Builder.",
            "有効化失敗：橋の建設ツールを起動できませんでした。Bridge Builder のログを確認してください。",
            "활성화 실패: 게임이 교량 건설 도구를 시작하지 못했습니다. Bridge Builder 로그를 확인하세요.",
            "Aktywacja nie powiodła się: gra nie uruchomiła narzędzia budowy mostów. Sprawdź dziennik Bridge Builder.",
            "Falha ao ativar: o jogo não conseguiu iniciar a ferramenta de construção de pontes. Consulte o log do Bridge Builder.",
            "Ошибка активации: игра не смогла запустить инструмент строительства мостов. См. журнал Bridge Builder."
        },
        ["ActivateFailed"] = new[]
        {
            "Activation failed due to an unexpected error. See the Bridge Builder log.",
            "激活失败：发生意外错误。请查看 Bridge Builder 日志。",
            "啟用失敗：發生非預期錯誤。請查看 Bridge Builder 日誌。",
            "Aktivierung aufgrund eines unerwarteten Fehlers fehlgeschlagen. Siehe Bridge-Builder-Protokoll.",
            "Error inesperado al activar. Consulta el registro de Bridge Builder.",
            "Échec de l’activation suite à une erreur inattendue. Consultez le journal de Bridge Builder.",
            "Attivazione fallita per un errore imprevisto. Consulta il registro di Bridge Builder.",
            "予期しないエラーにより有効化に失敗しました。Bridge Builder のログを確認してください。",
            "예기치 않은 오류로 활성화하지 못했습니다. Bridge Builder 로그를 확인하세요.",
            "Aktywacja nie powiodła się z powodu nieoczekiwanego błędu. Sprawdź dziennik Bridge Builder.",
            "Falha ao ativar devido a um erro inesperado. Consulte o log do Bridge Builder.",
            "Активация не удалась из-за непредвиденной ошибки. См. журнал Bridge Builder."
        },
        ["ActivateUnloaded"] = new[]
        {
            "Activation failed: this bridge prefab is not loaded.",
            "激活失败：该桥梁 Prefab 当前没有加载。",
            "啟用失敗：該橋梁 Prefab 目前未載入。",
            "Aktivierung fehlgeschlagen: Brücken-Prefab nicht geladen.",
            "Error al activar: el prefab no está cargado.",
            "Activation impossible : prefab du pont non chargé.",
            "Attivazione fallita: prefab del ponte non caricato.",
            "起動失敗：橋の Prefab が読み込まれていません。",
            "활성화 실패: 교량 프리팹이 로드되지 않았습니다.",
            "Aktywacja nie powiodła się: prefab mostu nie jest wczytany.",
            "Falha ao ativar: prefab da ponte não carregado.",
            "Ошибка активации: prefab моста не загружен."
        },
        ["RenameInvalid"] = new[]
        {
            "Renaming failed: invalid prefab UUID.",
            "改名失败：Prefab UUID 无效。",
            "更名失敗：Prefab UUID 無效。",
            "Umbenennen fehlgeschlagen: Ungültige Prefab-UUID.",
            "Error al renombrar: UUID del prefab inválido.",
            "Renommage impossible : UUID du prefab invalide.",
            "Rinomina fallita: UUID del prefab non valido.",
            "名前変更失敗：Prefab の UUID が無効です。",
            "이름 변경 실패: 프리팹 UUID가 잘못되었습니다.",
            "Zmiana nazwy nie powiodła się: nieprawidłowy UUID prefabu.",
            "Falha ao renomear: UUID do prefab inválido.",
            "Ошибка переименования: неверный UUID prefab."
        },
        ["NameRequired"] = new[]
        {
            "Renaming failed: display name cannot be empty.",
            "改名失败：注册名称不能为空。",
            "更名失敗：註冊名稱不能為空。",
            "Umbenennen fehlgeschlagen: Anzeigename darf nicht leer sein.",
            "Error al renombrar: el nombre no puede estar vacío.",
            "Renommage impossible : le nom ne peut pas être vide.",
            "Rinomina fallita: il nome non può essere vuoto.",
            "名前変更失敗：表示名は空にできません。",
            "이름 변경 실패: 표시 이름을 입력하세요.",
            "Zmiana nazwy nie powiodła się: nazwa nie może być pusta.",
            "Falha ao renomear: o nome não pode estar vazio.",
            "Ошибка переименования: название не может быть пустым."
        },
        ["RenameFailed"] = new[]
        {
            "Renaming failed: assetInfo was not found or could not be saved.",
            "改名失败：找不到注册记录或无法保存。",
            "更名失敗：找不到註冊記錄或無法儲存。",
            "Umbenennen fehlgeschlagen: Registrierung fehlt oder konnte nicht gespeichert werden.",
            "Error al renombrar: registro ausente o imposible de guardar.",
            "Renommage impossible : enregistrement absent ou non sauvegardé.",
            "Rinomina fallita: registrazione assente o non salvabile.",
            "名前変更失敗：登録が見つからないか保存できません。",
            "이름 변경 실패: 등록 기록이 없거나 저장할 수 없습니다.",
            "Zmiana nazwy nie powiodła się: brak rejestracji lub błąd zapisu.",
            "Falha ao renomear: registro ausente ou não foi possível salvar.",
            "Ошибка переименования: запись не найдена или не сохранена."
        },
        ["Renamed"] = new[]
        {
            "Bridge name changed to “{0}”.",
            "桥梁名称已改为“{0}”。",
            "橋梁名稱已改為「{0}」。",
            "Brückenname in „{0}“ geändert.",
            "Nombre del puente cambiado a «{0}».",
            "Nom du pont changé en « {0} ».",
            "Nome del ponte cambiato in «{0}».",
            "橋の名前を「{0}」に変更しました。",
            "교량 이름을 “{0}”(으)로 변경했습니다.",
            "Zmieniono nazwę mostu na „{0}”.",
            "Nome da ponte alterado para “{0}”.",
            "Название моста изменено на «{0}»."
        },
        ["DeletePending"] = new[]
        {
            "Deletion is pending. Cleanup may resume after restarting the game. See the Bridge Builder log.",
            "删除待处理。重启游戏后可能继续清理，详情请查看 Bridge Builder 日志。",
            "刪除待處理。重新啟動遊戲後可能繼續清理，詳情請查看 Bridge Builder 日誌。",
            "Die Löschung steht noch aus. Die Bereinigung kann nach dem Spielneustart fortgesetzt werden. Details stehen im Bridge-Builder-Protokoll.",
            "La eliminación está pendiente. La limpieza puede continuar al reiniciar el juego. Consulta el registro de Bridge Builder.",
            "La suppression est en attente. Le nettoyage pourra reprendre après le redémarrage du jeu. Consultez le journal de Bridge Builder.",
            "Eliminazione in sospeso. La pulizia potrebbe riprendere al riavvio del gioco. Consulta il registro di Bridge Builder.",
            "削除は保留中です。ゲームの再起動後に処理が再開される場合があります。Bridge Builder のログをご確認ください。",
            "삭제가 보류 중입니다. 게임을 다시 시작하면 정리가 재개될 수 있습니다. Bridge Builder 로그를 확인하세요.",
            "Usuwanie jest w toku. Czyszczenie może zostać wznowione po ponownym uruchomieniu gry. Sprawdź dziennik Bridge Builder.",
            "A exclusão está pendente. A limpeza pode continuar após reiniciar o jogo. Consulte o registro do Bridge Builder.",
            "Удаление отложено. Очистка может возобновиться после перезапуска игры. Подробности в журнале Bridge Builder."
        },
        ["DeleteUnsafe"] = new[]
        {
            "Deletion failed: could not safely remove placed instances. Prefab and assetInfo retained.",
            "删除失败：无法安全移除地图实例，因此保留了 Prefab 和 UUID 注册记录。",
            "刪除失敗：無法安全移除地圖實例，因此保留了 Prefab 和 UUID 註冊記錄。",
            "Löschen fehlgeschlagen: Gebaute Exemplare nicht sicher entfernbar. Prefab und Registrierung beibehalten.",
            "Error al eliminar instancias del mapa de forma segura. Se conservan prefab y registro.",
            "Suppression sûre des exemplaires impossible. Prefab et enregistrement conservés.",
            "Impossibile rimuovere le istanze in sicurezza. Prefab e registrazione conservati.",
            "配置済みの橋を安全に削除できません。Prefab と登録は保持されました。",
            "배치된 교량을 안전하게 삭제할 수 없습니다. 프리팹과 등록 기록을 유지했습니다.",
            "Nie można bezpiecznie usunąć wystąpień. Zachowano prefab i rejestrację.",
            "Não foi possível remover as instâncias com segurança. Prefab e registro mantidos.",
            "Нельзя безопасно удалить экземпляры. Prefab и регистрация сохранены."
        },
        ["Deleted"] = new[]
        {
            "Deleted “{0}”, its {1} placed instances and UUID assetInfo.",
            "已删除“{0}”、其 {1} 个地图实例及 UUID 注册记录。",
            "已刪除「{0}」、其 {1} 個地圖實例及 UUID 註冊記錄。",
            "„{0}“, {1} gebaute Exemplare und UUID-Registrierung gelöscht.",
            "Se eliminaron «{0}», sus {1} instancias y el registro UUID.",
            "« {0} », ses {1} exemplaires et son UUID ont été supprimés.",
            "Eliminati «{0}», le sue {1} istanze e la registrazione UUID.",
            "「{0}」、配置済み {1} 個、UUID 登録を削除しました。",
            "“{0}”, 배치된 인스턴스 {1}개 및 UUID 등록을 삭제했습니다.",
            "Usunięto „{0}”, jego wystąpienia ({1}) i rejestrację UUID.",
            "“{0}”, suas {1} instâncias e o registro UUID foram excluídos.",
            "Удалены «{0}», его экземпляры ({1}) и регистрация UUID."
        },
        ["DeleteIncomplete"] = new[]
        {
            "Deletion incomplete: prefab assets or UUID assetInfo remain. See the report.",
            "删除未完成：Prefab 资产或 UUID 注册记录仍然存在；请查看报告。",
            "刪除未完成：Prefab 資產或 UUID 註冊記錄仍然存在；請查看報告。",
            "Löschen unvollständig: Prefab-Assets oder UUID-Registrierung verbleiben. Siehe Bericht.",
            "Eliminación incompleta: quedan recursos o el registro UUID. Consulta el informe.",
            "Suppression incomplète : des objets ou l’UUID subsistent. Consultez le rapport.",
            "Eliminazione incompleta: restano risorse o registrazione UUID. Consulta il rapporto.",
            "削除未完了：アセットまたは UUID 登録が残っています。レポートを確認してください。",
            "삭제 미완료: 에셋 또는 UUID 등록이 남아 있습니다. 보고서를 확인하세요.",
            "Usuwanie niepełne: pozostały zasoby lub UUID. Sprawdź raport.",
            "Exclusão incompleta: restam recursos ou registro UUID. Consulte o relatório.",
            "Удаление не завершено: остались ресурсы или UUID. См. отчёт."
        },
    };

    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Cache = new(StringComparer.Ordinal);

    internal static IReadOnlyDictionary<string, string> ForLocale(string? localeId)
    {
        var locale = UiStringCatalog.Resolve(localeId);
        lock (Cache)
        {
            if (Cache.TryGetValue(locale, out var cached)) return cached;
            var column = Array.IndexOf(LocaleIds, locale);
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in Entries)
                result[entry.Key] = column >= 0 && column < entry.Value.Length &&
                    !string.IsNullOrEmpty(entry.Value[column]) ? entry.Value[column] : entry.Value[0];
            Cache[locale] = result;
            return result;
        }
    }

    internal static string Get(string key, params object[] arguments) =>
        Format(UiStringCatalog.Current.LocaleId, key, arguments);

    internal static string Format(string? localeId, string key, params object[] arguments)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        var table = ForLocale(localeId);
        if (!table.TryGetValue(key, out var text))
            return "Bridge Builder"; // Missing keys are rejected by the localization check.
        if (arguments.Length == 0) return text;
        try { return string.Format(CultureInfo.CurrentCulture, text, arguments); }
        catch (FormatException)
        {
            // A bad community translation must not unwind the simulation update.
            return string.Format(CultureInfo.InvariantCulture, Entries[key][0], arguments);
        }
    }
}

/// <summary>Retain the key and original arguments so existing status messages also change language.</summary>
internal sealed class RuntimeUiMessage
{
    private readonly string _key;
    private readonly object[] _arguments;

    internal RuntimeUiMessage(string key, params object[] arguments)
    {
        _key = key;
        _arguments = arguments;
    }

    internal string Text => RuntimeUiText.Get(_key, _arguments);
}
