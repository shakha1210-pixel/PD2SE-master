using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace PD2.Services
{
	public class LocalizationService : INotifyPropertyChanged
	{
		public static LocalizationService Instance { get; } = new();

		private string currentLanguage = "uz";

		public event PropertyChangedEventHandler? PropertyChanged;

		public string CurrentLanguage
		{
			get => currentLanguage;
			set
			{
				string normalized = value == "en" ? "en" : "uz";
				if (currentLanguage == normalized) return;
				currentLanguage = normalized;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
			}
		}

		public string this[string key] => Get(key);

		public string Get(string key)
		{
			var dict = currentLanguage == "en" ? En : Uz;
			if (dict.TryGetValue(key, out string? val)) return val;
			if (En.TryGetValue(key, out string? fallback)) return fallback;
			return key;
		}

		private static readonly Dictionary<string, string> Uz = new()
		{
			["AppTitle"] = "PD2SE Glass",
			["AppSubtitle"] = "PAYDAY 2 Save Muharriri",
			["NavOverview"] = "Umumiy ko'rinish",
			["NavTree"] = "Ma'lumotlar daraxti",
			["NavCrypto"] = "Shifrlash va eksport",
			["NavGuide"] = "Qo'llanma",

			["OpenFile"] = "Fayl ochish",
			["SaveFile"] = "Saqlash",
			["SaveAs"] = "Boshqacha saqlash",
			["FindSteam"] = "Steam save topish",
			["CloseFile"] = "Yopish",
			["ThemeDark"] = "Tungi",
			["ThemeLight"] = "Yorug'",

			["StatusNoFile"] = "Fayl tanlanmagan",
			["StatusEncrypted"] = "Shifrlangan (.sav)",
			["StatusDecrypted"] = "Ochilgan (Decrypted)",
			["StatusUnsaved"] = "Saqlanmagan o'zgarishlar",
			["StatusSynced"] = "Saqlangan",

			["DropTitle"] = "PAYDAY 2 save faylini shu yerga tashlang",
			["DropSubtitle"] = "save098.sav yoki save000.sav faylini tortib keling yohud pastdagi tugma orqali tanlang",
			["BrowseButton"] = "Kompyuterdan tanlash",
			["SteamButton"] = "Steam papkasidan topish",

			["SectionOverview"] = "Save fayl tahlili va tezkor boshqaruv",
			["CardFormat"] = "Format va holat",
			["CardIntegrity"] = "Tekshiruv (MD5 Hash)",
			["CardStats"] = "Ma'lumotlar hajmi",
			["LabelVersion"] = "Save versiyasi",
			["LabelMode"] = "Kirish holati",
			["LabelFileSize"] = "Fayl hajmi",
			["LabelTotalNodes"] = "Jami tugunlar",
			["LabelRootKeys"] = "Asosiy bo'limlar",
			["LabelHeaderHash"] = "Header MD5",
			["LabelGameDataHash"] = "GameData MD5",
			["LabelFooterHash"] = "Footer MD5",
			["LabelMasterHash"] = "Asosiy Save Hash",
			["Valid"] = "To'g'ri",
			["Invalid"] = "Mos emas",

			["QuickManagersTitle"] = "Tezkor tahrir (Topilgan asosiy ko'rsatkichlar)",
			["QuickManagersSubtitle"] = "Yuklangan save faylidan topilgan asosiy o'yin ko'rsatkichlarini tezkor o'zgartiring",
			["QuickManagersEmpty"] = "Bu faylda standart tezkor bo'limlar (MoneyManager, ExperienceManager va h.k.) topilmadi. Barcha ma'lumotlarni 'Ma'lumotlar daraxti' bo'limidan tahrirlashingiz mumkin.",
			["ApplyQuick"] = "Qo'llash",
			["OpenInTree"] = "Daraxtda ko'rish",

			["RootSectionsTitle"] = "Asosiy bo'limlar (Root Dictionaries)",
			["ItemsCount"] = "ta element",

			["SearchPlaceholder"] = "Kalit yoki qiymat bo'yicha qidirish...",
			["FilterAll"] = "Barchasi",
			["FilterEncoded"] = "Shifrlangan matn",
			["FilterNumbers"] = "Raqamlar",
			["FilterStrings"] = "Matnlar",
			["FilterBools"] = "Mantiqiy",
			["ExpandTop"] = "Kengaytirish",
			["CollapseAll"] = "Yig'ish",

			["InspectorTitle"] = "Tanlangan tugun muharriri",
			["InspectorEmpty"] = "Qiymatini ko'rish yoki tahrirlash uchun chap tarafdagi daraxtdan biror elementni tanlang.",
			["LabelPath"] = "To'liq yo'l",
			["LabelKey"] = "Kalit (Key)",
			["LabelType"] = "Ma'lumot turi",
			["LabelValue"] = "Qiymat",
			["ApplyValue"] = "Qiymatni yangilash",
			["ConvertEncoded"] = "EncodedString ga o'tkazish",
			["ConvertPlain"] = "Oddiy String ga o'tkazish",
			["AddEntryTitle"] = "Shu lug'atga yangi kalit qo'shish",
			["NewKeyPlaceholder"] = "Yangi kalit nomi...",
			["NewValuePlaceholder"] = "Boshlang'ich qiymat...",
			["AddKeyButton"] = "Qo'shish",
			["DeleteKeyButton"] = "Tanlangan kalitni o'chirish",

			["CryptoTitle"] = "Shifrlash, Ochish va Eksport",
			["CryptoSubtitle"] = "PAYDAY 2 shifrlash algoritmi (XOR + Special MD5) bilan xavfsiz ishlash",
			["OptAutoBackup"] = "Saqlashdan oldin avtomatik .bak zaxira nusxa yaratish (Tavsiya etiladi)",
			["OptEncryptSave"] = "Saqlashda faylni PAYDAY 2 retail formatida shifrlash",
			["BtnDecryptSave"] = "Shifrni ochib saqlash (Decrypt)",
			["BtnDecryptDesc"] = "Faylni o'qiladigan/ochiq binary ko'rinishda saqlaydi (-e false)",
			["BtnEncryptSave"] = "Shifrlab saqlash (Re-Encrypt)",
			["BtnEncryptDesc"] = "Barcha MD5 va Maxsus Save Hash larni qayta hisoblab shifrlaydi (-e true)",
			["BtnExportJson"] = "JSON formatida eksport qilish",
			["BtnExportJsonDesc"] = "Tahlil qilish uchun barcha GameData daraxtini chiroyli JSON faylga chiqaradi",

			["GuideTitle"] = "Foydalanish qo'llanmasi",
			["GuideBody1Title"] = "1. Save fayl qayerda joylashgan?",
			["GuideBody1Text"] = "Steam odatda PAYDAY 2 save faylini quyidagi manzilda saqlaydi:\nC:\\Program Files (x86)\\Steam\\userdata\\<SteamID>\\218620\\remote\\save098.sav\nYuqoridagi 'Steam save topish' tugmasi orqali uni avtomatik qidirishingiz mumkin.",
			["GuideBody2Title"] = "2. Xavfsizlik va zaxira nusxa",
			["GuideBody2Text"] = "Tahrirlashdan oldin har doim zaxira nusxa saqlab qo'ying. Dastur default holatda har bir saqlashda .bak fayl yaratadi va o'yin kutgan barcha MD5 nazorat summalarini avtomatik yangilaydi.",
			["GuideBody3Title"] = "3. Shifrlangan qiymatlar (EncodedString)",
			["GuideBody3Text"] = "PAYDAY 2 pul, tajriba va boshqa muhim raqamlarni maxsus shifrlangan matn (UnencodedString) sifatida saqlaydi. PD2SE ularni avtomatik ochib ko'rsatadi va saqlashda to'g'ri kodlaydi.",
			["GuideBody4Title"] = "4. Buyruq satri (CLI) mosligi",
			["GuideBody4Text"] = "Asl PD2SE buyruqlari ham to'liq ishlaydi:\nPD2SE.exe -i save000.sav -o output.sav\nPD2SE.exe -i output.sav -e true -o newsave.sav",

			["ToastOpened"] = "Fayl muvaffaqiyatli yuklandi",
			["ToastSaved"] = "Fayl muvaffaqiyatli saqlandi",
			["ToastBackup"] = "Zaxira nusxa yaratildi",
			["ToastUpdated"] = "Qiymat yangilandi (Saqlash tugmasini bosing)",
			["ToastAdded"] = "Yangi kalit qo'shildi",
			["ToastDeleted"] = "Kalit o'chirildi",
			["ToastJsonExported"] = "JSON eksport qilindi",
			["ToastNoSteamSave"] = "Kompyuterda lokal Steam PAYDAY 2 save fayli topilmadi",
			["ToastSteamFound"] = "Lokal Steam save topildi va yuklandi",
			["ErrInvalidValue"] = "Qiymat tanlangan ma'lumot turiga mos kelmadi",
			["ErrNonAscii"] = "PAYDAY 2 satrlari faqat ASCII (lotin) belgilarini qo'llab-quvvatlaydi",
			["ErrDuplicateKey"] = "Bu lug'atda bunday kalit allaqachon mavjud",
			["ErrOpenFailed"] = "Faylni ochishda xatolik"
		};

		private static readonly Dictionary<string, string> En = new()
		{
			["AppTitle"] = "PD2SE Glass",
			["AppSubtitle"] = "PAYDAY 2 Save Editor",
			["NavOverview"] = "Overview",
			["NavTree"] = "Save Tree",
			["NavCrypto"] = "Crypto & Export",
			["NavGuide"] = "Guide",

			["OpenFile"] = "Open File",
			["SaveFile"] = "Save",
			["SaveAs"] = "Save As",
			["FindSteam"] = "Find Steam Save",
			["CloseFile"] = "Close",
			["ThemeDark"] = "Dark",
			["ThemeLight"] = "Light",

			["StatusNoFile"] = "No file loaded",
			["StatusEncrypted"] = "Encrypted (.sav)",
			["StatusDecrypted"] = "Decrypted",
			["StatusUnsaved"] = "Unsaved changes",
			["StatusSynced"] = "Saved",

			["DropTitle"] = "Drop your PAYDAY 2 save file here",
			["DropSubtitle"] = "Drag & drop save098.sav or save000.sav, or choose a file using the buttons below",
			["BrowseButton"] = "Browse Computer",
			["SteamButton"] = "Locate Steam Save",

			["SectionOverview"] = "Save Diagnostics & Quick Control",
			["CardFormat"] = "Format & State",
			["CardIntegrity"] = "Integrity (MD5 Hash)",
			["CardStats"] = "Structure Metrics",
			["LabelVersion"] = "Save Version",
			["LabelMode"] = "Input Format",
			["LabelFileSize"] = "File Size",
			["LabelTotalNodes"] = "Total Nodes",
			["LabelRootKeys"] = "Root Sections",
			["LabelHeaderHash"] = "Header MD5",
			["LabelGameDataHash"] = "GameData MD5",
			["LabelFooterHash"] = "Footer MD5",
			["LabelMasterHash"] = "Master Save Hash",
			["Valid"] = "Valid",
			["Invalid"] = "Mismatch",

			["QuickManagersTitle"] = "Quick Edit (Detected Core Metrics)",
			["QuickManagersSubtitle"] = "Modify common game progression values detected inside the loaded save file",
			["QuickManagersEmpty"] = "No standard quick-manager keys (MoneyManager, ExperienceManager, etc.) were detected in this file. You can inspect and edit every key inside 'Save Tree'.",
			["ApplyQuick"] = "Apply",
			["OpenInTree"] = "Open in Tree",

			["RootSectionsTitle"] = "Root Sections (Top-Level Dictionaries)",
			["ItemsCount"] = "items",

			["SearchPlaceholder"] = "Search keys or values...",
			["FilterAll"] = "All",
			["FilterEncoded"] = "Encoded",
			["FilterNumbers"] = "Numbers",
			["FilterStrings"] = "Strings",
			["FilterBools"] = "Booleans",
			["ExpandTop"] = "Expand",
			["CollapseAll"] = "Collapse",

			["InspectorTitle"] = "Node Inspector & Editor",
			["InspectorEmpty"] = "Select any key or value in the tree on the left to inspect or edit it.",
			["LabelPath"] = "Full Path",
			["LabelKey"] = "Key",
			["LabelType"] = "Binary Type",
			["LabelValue"] = "Value",
			["ApplyValue"] = "Update Value",
			["ConvertEncoded"] = "Switch to EncodedString",
			["ConvertPlain"] = "Switch to Plain String",
			["AddEntryTitle"] = "Add Entry to Selected Dictionary",
			["NewKeyPlaceholder"] = "New key name...",
			["NewValuePlaceholder"] = "Initial value...",
			["AddKeyButton"] = "Add Key",
			["DeleteKeyButton"] = "Delete Selected Entry",

			["CryptoTitle"] = "Encryption, Decryption & Export",
			["CryptoSubtitle"] = "Safe handling with PAYDAY 2 XOR cipher and Special MD5 validation",
			["OptAutoBackup"] = "Automatically create a .bak backup before overwriting (Recommended)",
			["OptEncryptSave"] = "Encrypt output in PAYDAY 2 retail format when saving",
			["BtnDecryptSave"] = "Export Decrypted (.sav)",
			["BtnDecryptDesc"] = "Writes a decrypted binary save file (-e false)",
			["BtnEncryptSave"] = "Export Re-Encrypted (.sav)",
			["BtnEncryptDesc"] = "Rebuilds block MD5s and Master Save Hash then encrypts (-e true)",
			["BtnExportJson"] = "Export JSON Snapshot",
			["BtnExportJsonDesc"] = "Dumps the full deserialized GameData dictionary to readable JSON",

			["GuideTitle"] = "User Guide",
			["GuideBody1Title"] = "1. Where are PAYDAY 2 saves located?",
			["GuideBody1Text"] = "Steam stores PAYDAY 2 PC retail saves at:\nC:\\Program Files (x86)\\Steam\\userdata\\<SteamID>\\218620\\remote\\save098.sav\nClick 'Find Steam Save' above to scan standard Steam folders automatically.",
			["GuideBody2Title"] = "2. Safety & Automatic Backups",
			["GuideBody2Text"] = "Always keep a backup before modifying game saves. By default, PD2SE creates a .bak copy before overwriting and recalculates every block MD5 and Master Save Hash.",
			["GuideBody3Title"] = "3. Encoded Values (UnencodedString)",
			["GuideBody3Text"] = "PAYDAY 2 obfuscates sensitive numbers (money, XP, skill points) inside encoded strings. PD2SE automatically decodes them for editing and re-encodes them properly when saving.",
			["GuideBody4Title"] = "4. CLI Compatibility",
			["GuideBody4Text"] = "Original PD2SE command-line flags remain supported:\nPD2SE.exe -i save000.sav -o output.sav\nPD2SE.exe -i output.sav -e true -o newsave.sav",

			["ToastOpened"] = "Save file loaded successfully",
			["ToastSaved"] = "Save file written successfully",
			["ToastBackup"] = "Backup created",
			["ToastUpdated"] = "Value updated (click Save to write to disk)",
			["ToastAdded"] = "Entry added",
			["ToastDeleted"] = "Entry deleted",
			["ToastJsonExported"] = "JSON snapshot exported",
			["ToastNoSteamSave"] = "No local Steam PAYDAY 2 save file found",
			["ToastSteamFound"] = "Steam save located and loaded",
			["ErrInvalidValue"] = "Value does not match the selected binary type",
			["ErrNonAscii"] = "PAYDAY 2 save strings only support ASCII characters",
			["ErrDuplicateKey"] = "This dictionary already contains that key",
			["ErrOpenFailed"] = "Failed to open save file"
		};
	}
}
