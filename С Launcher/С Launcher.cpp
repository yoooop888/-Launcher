#include <iostream>
#include <fstream>
#include <string>
#include <vector>
#include <filesystem>
#include <cstdlib>
#include <Windows.h>

namespace fs = std::filesystem;
using namespace std;

const string BASE_DIR = "C:\\MyCustomLauncher";
const string PROFILES_DIR = BASE_DIR + "\\profiles";
const string CONFIG_FILE = BASE_DIR + "\\config.txt";
const string MANIFEST_URL = "https://mojang.com";

void setColor(int color) {
    SetConsoleTextAttribute(GetStdHandle(STD_OUTPUT_HANDLE), color);
}

// Надёжное скачивание файлов через встроенный в Windows curl
bool downloadFile(const string& url, const string& savePath) {
    // Флаг -s (тихий режим), -L (переход по редиректам), -o (куда сохранить)
    string command = "curl -s -L \"" + url + "\" -o \"" + savePath + "\"";
    int result = system(command.c_str());
    return (result == 0 && fs::exists(savePath) && fs::file_size(savePath) > 0);
}

void initLauncher() {
    if (!fs::exists(BASE_DIR)) fs::create_directories(BASE_DIR);
    if (!fs::exists(PROFILES_DIR)) fs::create_directories(PROFILES_DIR);
}

void saveConfig(const string& nickname, int ramMB) {
    ofstream file(CONFIG_FILE);
    if (file.is_open()) {
        file << nickname << "\n" << ramMB << "\n";
        file.close();
    }
}

void loadConfig(string& nickname, int& ramMB) {
    ifstream file(CONFIG_FILE);
    if (file.is_open()) {
        getline(file, nickname);
        file >> ramMB;
        file.close();
    }
}

// Поиск ссылки на JSON нужной версии в манифесте Mojang
string findVersionUrl(const string& manifestPath, const string& targetVersion) {
    ifstream file(manifestPath);
    if (!file.is_open()) return "";

    string content((istreambuf_iterator<char>(file)), istreambuf_iterator<char>());
    string searchKey = "\"id\": \"" + targetVersion + "\"";
    size_t pos = content.find(searchKey);
    if (pos == string::npos) return "";

    size_t urlPos = content.find("\"url\": \"", pos);
    if (urlPos == string::npos) return "";

    urlPos += 8;
    size_t endPos = content.find("\"", urlPos);
    return content.substr(urlPos, endPos - urlPos);
}

// Поиск прямой ссылки на client.jar внутри JSON версии
string findClientJarUrl(const string& versionJsonPath) {
    ifstream file(versionJsonPath);
    if (!file.is_open()) return "";

    string content((istreambuf_iterator<char>(file)), istreambuf_iterator<char>());
    size_t downloadsPos = content.find("\"downloads\"");
    if (downloadsPos == string::npos) return "";

    size_t clientPos = content.find("\"client\"", downloadsPos);
    if (clientPos == string::npos) return "";

    size_t urlPos = content.find("\"url\": \"", clientPos);
    if (urlPos == string::npos) return "";

    urlPos += 8;
    size_t endPos = content.find("\"", urlPos);
    return content.substr(urlPos, endPos - urlPos);
}

void createCustomProfile() {
    system("cls");
    setColor(11);
    cout << "=== СОЗДАНИЕ НОВОЙ СОБСТВЕННОЙ СБОРКИ ===\n\n";
    setColor(7);

    string profileName;
    string mcVersion;

    cout << "1. Придумай имя сборки (ТОЛЬКО английские буквы и цифры, без пробелов): ";
    cin >> profileName;

    cout << "2. Введи версию Minecraft (например 1.20.1 или 1.21.4): ";
    cin >> mcVersion;

    string profilePath = PROFILES_DIR + "\\" + profileName;
    if (fs::exists(profilePath)) {
        setColor(12);
        cout << "\n[!] Сборка с таким именем уже существует!\n";
        setColor(7);
        system("pause");
        return;
    }

    fs::create_directories(profilePath + "\\mods");
    fs::create_directories(profilePath + "\\versions\\" + mcVersion);
    fs::create_directories(profilePath + "\\libraries");
    fs::create_directories(profilePath + "\\assets");

    cout << "\n[Этап 1/4] Подключаемся к серверам Mojang...\n";
    string manifestPath = BASE_DIR + "\\manifest.json";
    if (!downloadFile(MANIFEST_URL, manifestPath)) {
        setColor(12);
        cout << "[Ошибка] Не удалось скачать список версий! Проверь подключение к интернету.\n";
        setColor(7);
        fs::remove_all(profilePath);
        system("pause");
        return;
    }

    cout << "[Этап 2/4] Ищем версию " << mcVersion << " в базе Mojang...\n";
    string versionJsonUrl = findVersionUrl(manifestPath, mcVersion);
    if (versionJsonUrl.empty()) {
        setColor(12);
        cout << "[Ошибка] Версия " << mcVersion << " не найдена на серверах!\n";
        setColor(7);
        fs::remove_all(profilePath);
        system("pause");
        return;
    }

    string versionJsonPath = profilePath + "\\versions\\" + mcVersion + "\\" + mcVersion + ".json";
    if (!downloadFile(versionJsonUrl, versionJsonPath)) {
        setColor(12);
        cout << "[Ошибка] Не удалось скачать конфиг версии.\n";
        setColor(7);
        fs::remove_all(profilePath);
        system("pause");
        return;
    }

    cout << "[Этап 3/4] Получаем ссылку на ядро игры...\n";
    string clientJarUrl = findClientJarUrl(versionJsonPath);
    if (clientJarUrl.empty()) {
        setColor(12);
        cout << "[Ошибка] Ссылка на ядро игры не найдена.\n";
        setColor(7);
        fs::remove_all(profilePath);
        system("pause");
        return;
    }

    cout << "[Этап 4/4] Скачиваем ядро игры (" << mcVersion << ".jar). Подожди 5-15 секунд...\n";
    string clientJarPath = profilePath + "\\versions\\" + mcVersion + "\\" + mcVersion + ".jar";
    if (downloadFile(clientJarUrl, clientJarPath)) {
        setColor(10);
        cout << "\n[УСПЕХ] Сборка '" << profileName << "' создана!\n";
        cout << "Размер скачанного ядра: " << fs::file_size(clientJarPath) / (1024 * 1024) << " МБ\n";
        setColor(7);

        ofstream info(profilePath + "\\profile_info.txt");
        info << mcVersion << "\n";
        info.close();
    }
    else {
        setColor(12);
        cout << "[Ошибка] Сбой при загрузке ядра игры.\n";
        setColor(7);
        fs::remove_all(profilePath);
    }

    system("pause");
}

vector<string> getMyProfiles() {
    vector<string> profiles;
    if (fs::exists(PROFILES_DIR)) {
        for (const auto& entry : fs::directory_iterator(PROFILES_DIR)) {
            if (entry.is_directory()) {
                profiles.push_back(entry.path().filename().string());
            }
        }
    }
    return profiles;
}

void manageProfiles() {
    while (true) {
        vector<string> profiles = getMyProfiles();
        system("cls");
        setColor(11);
        cout << "=== ТВОИ СОБСТВЕННЫЕ СБОРКИ ===\n\n";
        setColor(7);

        if (profiles.empty()) {
            cout << "Список пуст. Вернись в меню и нажми 1, чтобы создать сборку!\n\n";
            system("pause");
            return;
        }

        for (size_t i = 0; i < profiles.size(); i++) {
            ifstream info(PROFILES_DIR + "\\" + profiles[i] + "\\profile_info.txt");
            string ver = "неизвестно";
            if (info.is_open()) getline(info, ver);
            cout << i + 1 << ". " << profiles[i] << " [Версия: " << ver << "]\n";
        }
        cout << "0. Назад в главное меню\n\n";
        cout << "Выбери номер сборки для управления: ";

        int pChoice;
        cin >> pChoice;

        if (pChoice == 0) return;
        if (pChoice > 0 && pChoice <= (int)profiles.size()) {
            string selectedName = profiles[pChoice - 1];
            string selectedPath = PROFILES_DIR + "\\" + selectedName;

            cout << "\nВыбрана сборка: " << selectedName << "\n";
            cout << "1. Открыть папку сборки (туда кидать моды в папку mods)\n";
            cout << "2. Удалить эту сборку\n";
            cout << "0. Отмена\n";
            cout << "Действие: ";

            int act;
            cin >> act;
            if (act == 1) {
                string cmd = "explorer \"" + selectedPath + "\"";
                system(cmd.c_str());
            }
            else if (act == 2) {
                fs::remove_all(selectedPath);
                setColor(10);
                cout << "Сборка удалена!\n";
                setColor(7);
                system("pause");
            }
        }
    }
}

int main() {
    SetConsoleCP(1251);
    SetConsoleOutputCP(1251);
    initLauncher();

    string nickname = "Vasya223557";
    int ramMB = 4096;
    loadConfig(nickname, ramMB);

    while (true) {
        system("cls");
        setColor(10);
        cout << "==================================================\n";
        cout << "       MY CUSTOM C++ MINECRAFT LAUNCHER v2.0      \n";
        cout << "==================================================\n\n";

        setColor(7);
        cout << "Папка лаунчера: " << BASE_DIR << "\n";
        cout << "Игрок: "; setColor(14); cout << nickname << "\n"; setColor(7);
        cout << "ОЗУ:   "; setColor(11); cout << ramMB << " МБ\n\n"; setColor(7);

        cout << "1. Создать НОВУЮ сборку (скачать с серверов Mojang)\n";
        cout << "2. Мои сборки (открыть папку / удалить)\n";
        cout << "3. Изменить никнейм\n";
        cout << "4. Изменить объём памяти (ОЗУ)\n";
        cout << "0. Выход\n\n";
        cout << "Выбери пункт: ";

        int choice;
        if (!(cin >> choice)) {
            cin.clear();
            cin.ignore(10000, '\n');
            continue;
        }

        if (choice == 0) break;
        else if (choice == 1) createCustomProfile();
        else if (choice == 2) manageProfiles();
        else if (choice == 3) {
            cout << "\nВведи новый ник: ";
            cin >> nickname;
            saveConfig(nickname, ramMB);
        }
        else if (choice == 4) {
            cout << "\nСколько МБ памяти выделить (например 2048, 4096, 8192): ";
            cin >> ramMB;
            saveConfig(nickname, ramMB);
        }
    }

    return 0;
}
