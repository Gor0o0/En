#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <ws2tcpip.h>
#include <array>
#include <algorithm>
#include <chrono>
#include <iostream>
#include <random>
#include <string>
#include <vector>
#pragma comment(lib, "Ws2_32.lib")

static bool sendLine(SOCKET s, const std::string& value) {
    std::string data = value + "\n"; size_t sent = 0;
    while (sent < data.size()) { int n = send(s, data.data() + sent, static_cast<int>(data.size() - sent), 0); if (n <= 0) return false; sent += static_cast<size_t>(n); }
    return true;
}
static bool readLine(SOCKET s, std::string& out) {
    out.clear(); char c; while (true) { int n = recv(s, &c, 1, 0); if (n <= 0) return false; if (c == '\n') return true; if (c != '\r') out.push_back(c); }
}
static std::string randomMove() { static std::mt19937 gen(std::random_device{}()); static const std::array<std::string, 5> m{"ROCK","SCISSORS","PAPER","LIZARD","SPOCK"}; return m[std::uniform_int_distribution<int>(0, 4)(gen)]; }
static std::string choose() {
    while (true) { std::cout << "Ход 1-Камень 2-Ножницы 3-Бумага 4-Ящерица 5-Спок, D-ничья, R-сдаюсь: "; std::string s; std::getline(std::cin, s);
        if (s == "D" || s == "d") return "DRAW"; if (s == "R" || s == "r") return "RESIGN";
        const std::array<std::string, 5> m{"ROCK","SCISSORS","PAPER","LIZARD","SPOCK"}; if (s.size() == 1 && s[0] >= '1' && s[0] <= '5') return m[s[0] - '1']; }
}
static int outcome(const std::string& a, const std::string& b) {
    if (a == b) return 0;
    if (a == "ROCK") return b == "SCISSORS" || b == "LIZARD" ? 1 : -1;
    if (a == "SCISSORS") return b == "PAPER" || b == "LIZARD" ? 1 : -1;
    if (a == "PAPER") return b == "ROCK" || b == "SPOCK" ? 1 : -1;
    if (a == "LIZARD") return b == "PAPER" || b == "SPOCK" ? 1 : -1;
    return b == "ROCK" || b == "SCISSORS" ? 1 : -1;
}
int main() {
    WSADATA wsa{}; if (WSAStartup(MAKEWORD(2, 2), &wsa)) return 1;
    std::cout << "TCP RPS server. Mode 1-Human/Human 2-Human/Computer 3-Computer/Computer: "; std::string choice; std::getline(std::cin, choice);
    const std::string mode = choice == "2" ? "H-C" : choice == "3" ? "C-C" : "H-H";
    std::cout << "Количество игр матча [3]: "; std::getline(std::cin, choice); int games = choice.empty() ? 3 : std::clamp(std::stoi(choice), 1, 20);
    SOCKET server = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP); sockaddr_in addr{}; addr.sin_family = AF_INET; addr.sin_addr.s_addr = htonl(INADDR_ANY); addr.sin_port = htons(5058);
    if (bind(server, reinterpret_cast<sockaddr*>(&addr), sizeof(addr)) || listen(server, 1)) { std::cerr << "Не удалось открыть порт 5058.\n"; closesocket(server); WSACleanup(); return 2; }
    std::cout << "Ожидаю клиента на порту 5058...\n"; SOCKET peer = accept(server, nullptr, nullptr); closesocket(server); if (peer == INVALID_SOCKET) { WSACleanup(); return 3; }
    sendLine(peer, "START|" + mode + "|" + std::to_string(games)); int matchS = 0, matchC = 0; std::array<int, 5> popularity{}; std::vector<std::string> reports;
    for (int game = 1; game <= games; ++game) {
        auto began = std::chrono::steady_clock::now(); int scoreS = 0, scoreC = 0; bool serverResigned = false, clientResigned = false; std::string rounds;
        for (int round = 1; round <= 5; ++round) {
            std::string sm = mode == "C-C" ? randomMove() : choose(); if (sm == "RESIGN") { serverResigned = true; rounds += "Сервер сдался.\n"; break; }
            sendLine(peer, "PROMPT|" + std::to_string(game) + "|" + std::to_string(round) + "|" + mode);
            std::string line; if (!readLine(peer, line)) { std::cerr << "Клиент отключился.\n"; closesocket(peer); WSACleanup(); return 4; }
            std::string cm = line.substr(line.find('|') + 1);
            if (cm == "RESIGN") { clientResigned = true; rounds += "Клиент сдался.\n"; break; }
            if (sm == "DRAW" || cm == "DRAW") {
                if (sm == "DRAW" && cm == "DRAW") { sendLine(peer, "DRAW_RESULT|ACCEPT"); rounds += "Предложение ничьей принято.\n"; break; }
                if (sm == "DRAW") { sendLine(peer, "DRAW_OFFER"); std::string decision; readLine(peer, decision); if (decision == "DECISION|ACCEPT") { rounds += "Предложение ничьей принято.\n"; break; } sm = mode == "C-C" ? randomMove() : choose(); }
                else { std::cout << "Клиент предлагает ничью. Принять? (y/n): "; std::getline(std::cin, choice); bool accept = choice == "y" || choice == "Y"; sendLine(peer, accept ? "DECISION|ACCEPT" : "DECISION|REJECT"); if (accept) { rounds += "Предложение ничьей принято.\n"; break; }
                    sendLine(peer, "PROMPT|" + std::to_string(game) + "|" + std::to_string(round) + "|" + mode); readLine(peer, line); cm = line.substr(line.find('|') + 1); if (cm == "RESIGN") { clientResigned = true; break; } }
            }
            const std::array<std::string, 5> m{"ROCK","SCISSORS","PAPER","LIZARD","SPOCK"}; for (int i = 0; i < 5; ++i) { popularity[i] += (sm == m[i]) + (cm == m[i]); }
            int result = outcome(sm, cm); if (result > 0) ++scoreS; else if (result < 0) ++scoreC; else { ++scoreS; ++scoreC; }
            std::string roundResult = result == 0 ? "ничья" : result > 0 ? "победа сервера" : "победа клиента";
            std::string summary = "Раунд " + std::to_string(round) + ": сервер=" + sm + ", клиент=" + cm + ", результат=" + roundResult + ", счёт=" + std::to_string(scoreS) + ":" + std::to_string(scoreC);
            rounds += summary + "\n"; std::cout << summary << "\n"; sendLine(peer, "ROUND|" + summary);
        }
        std::string result = serverResigned ? "Победа клиента" : clientResigned ? "Победа сервера" : scoreS == scoreC ? "Ничья" : scoreS > scoreC ? "Победа сервера" : "Победа клиента";
        if (result == "Победа сервера") ++matchS; else if (result == "Победа клиента") ++matchC;
        auto sec = std::chrono::duration_cast<std::chrono::seconds>(std::chrono::steady_clock::now() - began).count();
        std::string report = "Игра " + std::to_string(game) + ": " + result + ", " + std::to_string(scoreS) + ":" + std::to_string(scoreC) + ", длительность " + std::to_string(sec) + " сек.\n" + rounds;
        reports.push_back(report); sendLine(peer, "GAME|" + report); std::cout << report;
    }
    int most = 0, least = 0; for (int i = 1; i < 5; ++i) { if (popularity[i] > popularity[most]) most = i; if (popularity[i] < popularity[least]) least = i; }
    const std::array<std::string, 5> names{"Камень","Ножницы","Бумага","Ящерица","Спок"};
    std::string final = "ИТОГ МАТЧА " + std::to_string(matchS) + ":" + std::to_string(matchC) + "; популярная фигура: " + names[most] + "; непопулярная: " + names[least];
    sendLine(peer, "MATCH|" + final); sendLine(peer, "END"); std::cout << final << "\n"; closesocket(peer); WSACleanup(); return 0;
}
