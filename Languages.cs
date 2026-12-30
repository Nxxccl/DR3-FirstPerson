using System;
using System.Globalization;

internal enum Msg {
    Checksum,
    Download,
    Link,
    Custom,
    Disabled,
    Conflict,
    Version,
    Close,
    Unknown,
    Removed,
    Installed,
    Language,
    Title,
    Folder,
    Browse,
    Licenses,
    Uninstall,
    Install,
    Removing,
    Installing,
    Update,
    Select,
    Ready,
    Verify,
    Changed
}

internal static class I18n {
    internal static readonly string[] Names = {
        "简体中文", "繁體中文", "English", "日本語", "한국어",
        "Русский", "Français", "Deutsch", "Español", "Português (Brasil)"
    };
    internal static int Language = Detect(CultureInfo.CurrentUICulture);

    internal static int Detect(CultureInfo culture) {
        switch (culture.TwoLetterISOLanguageName) {
            case "zh":
                string tag = "-" + culture.Name.ToLowerInvariant() + "-";
                if (tag.Contains("-hant-") || tag.Contains("-cht-")) return 1;
                if (tag.Contains("-hans-")) return 0;
                return tag.Contains("-tw-") || tag.Contains("-hk-") || tag.Contains("-mo-") ? 1 : 0;
            case "ja": return 3;
            case "ko": return 4;
            case "ru": return 5;
            case "fr": return 6;
            case "de": return 7;
            case "es": return 8;
            case "pt": return 9;
            default: return 2;
        }
    }
    internal static string FontName() {
        switch (Language) {
            case 0: return "Microsoft YaHei UI";
            case 1: return "Microsoft JhengHei UI";
            case 3: return "Yu Gothic UI";
            case 4: return "Malgun Gothic";
            default: return "Segoe UI";
        }
    }
    internal static string T(Msg key) { return Strings[(int)key][Language]; }

    // Columns follow Names. Each key has one entry in every language.
    static readonly string[][] Strings = {
        // Checksum
        new[] {
            "ReShade 下载校验失败。",
            "ReShade 驗證失敗。",
            "ReShade download failed verification.",
            "ReShade の検証に失敗しました。",
            "ReShade 검증에 실패했습니다.",
            "Не удалось проверить ReShade.",
            "Échec de la vérification de ReShade.",
            "ReShade-Prüfung fehlgeschlagen.",
            "Error al verificar ReShade.",
            "Falha ao verificar o ReShade."
        },
        // Download
        new[] {
            "无法下载或校验 ReShade。请从 reshade.me 手动安装完整插件版后重试。",
            "無法下載或驗證 ReShade。請從 reshade.me 手動安裝完整支援附加元件的版本後再試。",
            "Download or verification failed. Install ReShade with full add-on support from reshade.me and retry.",
            "ReShade のダウンロードまたは検証に失敗しました。reshade.me からアドオン完全対応版を手動でインストールし、再試行してください。",
            "ReShade 다운로드 또는 검증에 실패했습니다. reshade.me에서 애드온을 완전히 지원하는 버전을 직접 설치한 후 다시 시도하세요.",
            "Не удалось скачать или проверить ReShade. Вручную установите версию с полной поддержкой дополнений с reshade.me и повторите попытку.",
            "Téléchargement ou vérification impossible. Installez ReShade avec prise en charge complète des modules depuis reshade.me, puis réessayez.",
            "Download oder Prüfung fehlgeschlagen. Installieren Sie ReShade mit voller Add-on-Unterstützung von reshade.me und versuchen Sie es erneut.",
            "No se pudo descargar o verificar ReShade. Instale la versión con soporte completo para complementos desde reshade.me y vuelva a intentarlo.",
            "Não foi possível baixar ou verificar o ReShade. Instale a versão com suporte completo a complementos em reshade.me e tente novamente."
        },
        // Link
        new[] {
            "请检查同名目录或链接。",
            "請檢查是否有同名資料夾或連結。",
            "Check for a directory or link at this path.",
            "同名のフォルダーやリンクがないか確認してください。",
            "같은 이름의 폴더나 링크가 있는지 확인하세요.",
            "Проверьте, нет ли папки или ссылки с тем же именем.",
            "Vérifiez si un dossier ou un lien porte déjà ce nom.",
            "Prüfen Sie, ob bereits ein Ordner oder Link mit diesem Namen existiert.",
            "Compruebe si ya existe una carpeta o un enlace con ese nombre.",
            "Verifique se já existe uma pasta ou um link com esse nome."
        },
        // Custom
        new[] {
            "检测到自定义插件目录，请用 ZIP 手动安装。",
            "偵測到自訂附加元件資料夾，請使用 ZIP 手動安裝。",
            "Custom add-on directory detected. Use the manual ZIP.",
            "アドオンの保存先が変更されています。ZIP 版を手動でインストールしてください。",
            "사용자 지정 애드온 폴더를 사용 중입니다. ZIP 파일로 직접 설치하세요.",
            "Выбрана нестандартная папка дополнений. Установите мод вручную из ZIP-архива.",
            "Dossier de modules personnalisé détecté. Utilisez le ZIP.",
            "Eigener Add-on-Ordner erkannt. Verwenden Sie die ZIP-Datei.",
            "Se detectó una carpeta de complementos personalizada. Use el ZIP.",
            "Pasta personalizada de complementos detectada. Use o ZIP."
        },
        // Disabled
        new[] {
            "请先在 ReShade 中启用 DR3 First Person。",
            "請先在 ReShade 中啟用 DR3 First Person。",
            "Enable DR3 First Person in ReShade first.",
            "先に ReShade で DR3 First Person を有効にしてください。",
            "먼저 ReShade에서 DR3 First Person을 활성화하세요.",
            "Сначала включите DR3 First Person в ReShade.",
            "Activez d’abord DR3 First Person dans ReShade.",
            "Aktivieren Sie zuerst DR3 First Person in ReShade.",
            "Active primero DR3 First Person en ReShade.",
            "Ative primeiro o DR3 First Person no ReShade."
        },
        // Conflict
        new[] {
            "无法确认已有图形组件，已保留原文件。请检查完整插件版 ReShade 或使用 ZIP。",
            "無法辨識現有的圖形元件，已保留原始檔案。請確認 ReShade 完整支援附加元件，或使用 ZIP 手動安裝。",
            "Existing graphics files preserved. Check ReShade full add-on support or use the ZIP.",
            "既存のグラフィック関連ファイルを識別できなかったため、そのまま残しました。ReShade がアドオン完全対応版か確認するか、ZIP 版をお使いください。",
            "기존 그래픽 구성 요소를 확인할 수 없어 원본 파일을 유지했습니다. ReShade의 애드온 완전 지원 여부를 확인하거나 ZIP 파일을 사용하세요.",
            "Не удалось распознать графические компоненты. Исходные файлы сохранены. Проверьте, полностью ли ReShade поддерживает дополнения, или используйте ZIP-архив.",
            "Composants graphiques non reconnus. Fichiers conservés. Vérifiez la prise en charge complète des modules dans ReShade ou utilisez le ZIP.",
            "Grafikkomponenten nicht erkannt. Dateien beibehalten. Prüfen Sie die volle Add-on-Unterstützung von ReShade oder verwenden Sie die ZIP-Datei.",
            "Componentes gráficos desconocidos. Se conservaron los archivos. Compruebe el soporte completo para complementos de ReShade o use el ZIP.",
            "Componentes gráficos desconhecidos. Os arquivos foram mantidos. Verifique o suporte completo a complementos do ReShade ou use o ZIP."
        },
        // Version
        new[] {
            "请选择 1.0.0.6 版 deadrising3.exe。",
            "請選擇 1.0.0.6 版的 deadrising3.exe。",
            "Select deadrising3.exe version 1.0.0.6.",
            "バージョン 1.0.0.6 の deadrising3.exe を選択してください。",
            "버전이 1.0.0.6인 deadrising3.exe를 선택하세요.",
            "Выберите deadrising3.exe версии 1.0.0.6.",
            "Sélectionnez deadrising3.exe en version 1.0.0.6.",
            "Wählen Sie deadrising3.exe in Version 1.0.0.6 aus.",
            "Seleccione deadrising3.exe de la versión 1.0.0.6.",
            "Selecione deadrising3.exe da versão 1.0.0.6."
        },
        // Close
        new[] {
            "请先退出游戏。",
            "請先關閉遊戲。",
            "Close Dead Rising 3 first.",
            "先にゲームを終了してください。",
            "먼저 게임을 종료하세요.",
            "Сначала закройте игру.",
            "Fermez d’abord le jeu.",
            "Beenden Sie zuerst das Spiel.",
            "Cierre el juego primero.",
            "Feche o jogo primeiro."
        },
        // Unknown
        new[] {
            "已有其他版本的插件，为避免覆盖已停止。",
            "無法辨識同名附加元件的版本，已保留原始檔案。",
            "Unknown add-on version preserved.",
            "同名のアドオンのバージョンを識別できなかったため、そのまま残しました。",
            "같은 이름의 애드온 버전을 확인할 수 없어 기존 파일을 유지했습니다.",
            "Версия одноимённого дополнения неизвестна. Файл сохранён без изменений.",
            "Un module du même nom a été conservé, car sa version est inconnue.",
            "Ein gleichnamiges Add-on mit unbekannter Version wurde beibehalten.",
            "Se conservó el complemento del mismo nombre porque se desconoce su versión.",
            "O complemento de mesmo nome foi mantido porque a versão é desconhecida."
        },
        // Removed
        new[] {
            "插件已移除。已保留 ReShade 和其他模组。",
            "已移除附加元件，並保留 ReShade 和其他模組。",
            "Add-on removed. ReShade and other mods were kept.",
            "アドオンを削除しました。ReShade と他の MOD は残っています。",
            "애드온을 제거했습니다. ReShade와 다른 모드는 유지했습니다.",
            "Дополнение удалено. ReShade и другие моды сохранены.",
            "Module désinstallé. ReShade et les autres mods sont conservés.",
            "Add-on entfernt. ReShade und andere Mods bleiben erhalten.",
            "Complemento eliminado. Se conservaron ReShade y los demás mods.",
            "Complemento removido. O ReShade e os outros mods foram mantidos."
        },
        // Installed
        new[] {
            "安装完成。进入单人游戏，步行时按 P 切换视角。",
            "安裝完成。進入單人遊戲後，步行時按 P 切換視角。",
            "Installed. Press P on foot in single player to switch views.",
            "インストール完了。シングルプレイで徒歩移動中に P キーで視点を切り替えられます。",
            "설치가 완료되었습니다. 싱글 플레이에서 도보 이동 중 P 키로 시점을 전환하세요.",
            "Готово. В одиночной игре вне транспорта нажимайте P для смены вида.",
            "Installation terminée. En solo, appuyez sur P à pied pour changer de vue.",
            "Installiert. Im Einzelspielermodus zu Fuß mit P die Ansicht wechseln.",
            "Instalación completa. En solitario, pulse P para cambiar de vista al ir a pie.",
            "Instalação concluída. No modo solo, pressione P a pé para mudar a visão."
        },
        // Language
        new[] {
            "语言",
            "語言",
            "Language",
            "言語",
            "언어",
            "Язык",
            "Langue",
            "Sprache",
            "Idioma",
            "Idioma"
        },
        // Title
        new[] {
            "丧尸围城 3  ·  第一人称",
            "Dead Rising 3 · 第一人稱",
            "Dead Rising 3  ·  First Person",
            "Dead Rising 3 · 一人称視点",
            "Dead Rising 3 · 1인칭 시점",
            "Dead Rising 3 · От первого лица",
            "Dead Rising 3 · Vue subjective",
            "Dead Rising 3 · Ego-Perspektive",
            "Dead Rising 3 · Primera persona",
            "Dead Rising 3 · Primeira pessoa"
        },
        // Folder
        new[] {
            "游戏目录",
            "遊戲資料夾",
            "Game folder",
            "ゲームフォルダー",
            "게임 폴더",
            "Папка игры",
            "Dossier du jeu",
            "Spielordner",
            "Carpeta del juego",
            "Pasta do jogo"
        },
        // Browse
        new[] {
            "浏览…",
            "瀏覽…",
            "Browse…",
            "参照…",
            "찾아보기…",
            "Обзор…",
            "Parcourir…",
            "Durchsuchen…",
            "Examinar…",
            "Procurar…"
        },
        // Licenses
        new[] {
            "开源许可",
            "開放原始碼授權",
            "Licenses",
            "ライセンス",
            "오픈 소스 라이선스",
            "Лицензии",
            "Licences libres",
            "Lizenzen",
            "Licencias",
            "Licenças"
        },
        // Uninstall
        new[] {
            "卸载插件",
            "解除安裝",
            "Uninstall",
            "アンインストール",
            "애드온 제거",
            "Удалить",
            "Désinstaller",
            "Deinstallieren",
            "Desinstalar",
            "Desinstalar"
        },
        // Install
        new[] {
            "一键安装",
            "一鍵安裝",
            "Install",
            "インストール",
            "원클릭 설치",
            "Установить",
            "Installer",
            "Installieren",
            "Instalar",
            "Instalar"
        },
        // Removing
        new[] {
            "正在卸载…",
            "正在解除安裝…",
            "Removing…",
            "削除中…",
            "제거 중…",
            "Удаление…",
            "Désinstallation…",
            "Deinstallation läuft…",
            "Desinstalando…",
            "Desinstalando…"
        },
        // Installing
        new[] {
            "正在检查依赖并安装插件…",
            "正在檢查必要元件並安裝附加元件…",
            "Checking dependencies and installing…",
            "必要なファイルを確認し、アドオンをインストールしています…",
            "필수 구성 요소 확인 및 애드온 설치 중…",
            "Проверка компонентов и установка дополнения…",
            "Vérification des dépendances et installation du module…",
            "Abhängigkeiten werden geprüft und das Add-on wird installiert…",
            "Verificando dependencias e instalando el complemento…",
            "Verificando dependências e instalando o complemento…"
        },
        // Update
        new[] {
            "更新 / 修复",
            "更新或修復",
            "Update / Repair",
            "更新または修復",
            "업데이트 또는 복구",
            "Обновить / исправить",
            "Mettre à jour / Réparer",
            "Update / Reparatur",
            "Actualizar / Reparar",
            "Atualizar / Reparar"
        },
        // Select
        new[] {
            "请选择游戏目录中的 deadrising3.exe（1.0.0.6）。",
            "請選擇遊戲資料夾中的 deadrising3.exe（1.0.0.6）。",
            "Browse to deadrising3.exe (1.0.0.6).",
            "ゲームフォルダー内の deadrising3.exe（1.0.0.6）を選択してください。",
            "게임 폴더에서 deadrising3.exe(1.0.0.6)를 선택하세요.",
            "Выберите deadrising3.exe (1.0.0.6) в папке игры.",
            "Sélectionnez deadrising3.exe (1.0.0.6) dans le dossier du jeu.",
            "Wählen Sie deadrising3.exe (1.0.0.6) im Spielordner aus.",
            "Seleccione deadrising3.exe (1.0.0.6) en la carpeta del juego.",
            "Selecione deadrising3.exe (1.0.0.6) na pasta do jogo."
        },
        // Ready
        new[] {
            "请先退出游戏。若缺少 ReShade，将从官网 reshade.me 下载完整插件版。",
            "請先關閉遊戲。若尚未安裝 ReShade，將從 reshade.me 下載完整支援附加元件的版本。",
            "Close the game. If ReShade is missing, setup will download it\nwith full add-on support from reshade.me.",
            "先にゲームを終了してください。ReShade がない場合は、\nreshade.me からアドオン完全対応版をダウンロードします。",
            "먼저 게임을 종료하세요. ReShade가 없으면 reshade.me에서\n애드온 완전 지원 버전을 다운로드합니다.",
            "Закройте игру. Если ReShade отсутствует, установщик скачает\nверсию с полной поддержкой дополнений с reshade.me.",
            "Fermez le jeu. Si ReShade est absent, la version avec prise en charge complète des modules sera téléchargée depuis reshade.me.",
            "Spiel beenden. Falls ReShade fehlt, wird die Version mit voller Add-on-Unterstützung von reshade.me geladen.",
            "Cierre el juego. Si falta ReShade, se descargará de reshade.me la versión con soporte completo para complementos.",
            "Feche o jogo. Se faltar o ReShade, a versão com suporte completo a complementos será baixada de reshade.me."
        },
        // Verify
        new[] {
            "文件校验失败，请重试。",
            "檔案驗證失敗，請再試一次。",
            "File verification failed. Please retry.",
            "ファイルの検証に失敗しました。再試行してください。",
            "파일 검증에 실패했습니다. 다시 시도하세요.",
            "Не удалось проверить файл. Повторите попытку.",
            "Échec de la vérification du fichier. Réessayez.",
            "Dateiprüfung fehlgeschlagen. Versuchen Sie es erneut.",
            "Error al verificar el archivo. Vuelva a intentarlo.",
            "Falha ao verificar o arquivo. Tente novamente."
        },
        // Changed
        new[] {
            "游戏或目录状态有变化，请退出游戏后重试。",
            "遊戲或資料夾的狀態已變更。請關閉遊戲後再試。",
            "The game or folder changed. Close the game and retry.",
            "ゲームまたはフォルダーの状態が変わりました。ゲームを終了して再試行してください。",
            "게임이나 폴더 상태가 변경되었습니다. 게임을 종료한 후 다시 시도하세요.",
            "Состояние игры или папки изменилось. Закройте игру и повторите попытку.",
            "Le jeu ou son dossier a changé. Fermez le jeu et réessayez.",
            "Spiel oder Ordner geändert. Beenden Sie das Spiel und versuchen Sie es erneut.",
            "El juego o su carpeta han cambiado. Cierre el juego y vuelva a intentarlo.",
            "O jogo ou a pasta mudou. Feche o jogo e tente novamente."
        },
    };
}
