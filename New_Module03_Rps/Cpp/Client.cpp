#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <ws2tcpip.h>
#include <iostream>
#include <random>
#include <string>
#pragma comment(lib, "Ws2_32.lib")
static bool sendLine(SOCKET s, const std::string& value) { std::string data = value + "\n"; size_t sent = 0; while (sent < data.size()) { int n = send(s, data.data() + sent, static_cast<int>(data.size() - sent), 0); if (n <= 0) return false; sent += static_cast<size_t>(n); } return true; }
static bool readLine(SOCKET s, std::string& out) { out.clear(); char c; while (true) { int n = recv(s, &c, 1, 0); if (n <= 0) return false; if (c == '\n') return true; if (c != '\r') out.push_back(c); } }
static std::string choose() { while (true) { std::cout << "Ваш ход 1-Камень 2-Ножницы 3-Бумага 4-Ящерица 5-Спок, D-ничья, R-сдаюсь: "; std::string s; std::getline(std::cin, s); if (s == "D" || s == "d") return "DRAW"; if (s == "R" || s == "r") return "RESIGN"; if (s.size() == 1 && s[0] >= '1' && s[0] <= '5') { const char* m[] = {"ROCK","SCISSORS","PAPER","LIZARD","SPOCK"}; return m[s[0] - '1']; } } }
int main() {
    WSADATA wsa{}; if (WSAStartup(MAKEWORD(2, 2), &wsa)) return 1;
    std::cout << "Сервер [127.0.0.1]: "; std::string host; std::getline(std::cin, host); if (host.empty()) host = "127.0.0.1";
    addrinfo hints{}; hints.ai_family = AF_INET; hints.ai_socktype = SOCK_STREAM; addrinfo* result = nullptr;
    if (getaddrinfo(host.c_str(), "5058", &hints, &result)) { WSACleanup(); return 2; }
    SOCKET s = socket(result->ai_family, result->ai_socktype, result->ai_protocol); int connected = connect(s, result->ai_addr, static_cast<int>(result->ai_addrlen)); freeaddrinfo(result);
    if (connected) { std::cerr << "Сервер не отвечает.\n"; closesocket(s); WSACleanup(); return 3; }
    std::string line; bool computer = false;
    while (readLine(s, line)) {
        if (line.rfind("START|", 0) == 0) { auto p = line.find('|', 6); std::string mode = line.substr(6, p - 6); computer = mode != "H-H"; std::cout << "Режим " << mode << "; матч из " << line.substr(p + 1) << " игр.\n"; }
        else if (line.rfind("PROMPT|", 0) == 0) {
            std::string move;
            if (computer) { static std::mt19937 gen(std::random_device{}()); const char* m[] = {"ROCK","SCISSORS","PAPER","LIZARD","SPOCK"}; move = m[std::uniform_int_distribution<int>(0,4)(gen)]; std::cout << "Компьютер выбрал фигуру.\n"; }
            else move = choose(); sendLine(s, "ACTION|" + move);
        }
        else if (line == "DRAW_OFFER") { std::cout << "Сервер предлагает ничью. Принять? (y/n): "; std::string answer; if (computer) answer = "y"; else std::getline(std::cin, answer); sendLine(s, answer == "y" || answer == "Y" ? "DECISION|ACCEPT" : "DECISION|REJECT"); }
        else if (line == "END") break;
        else if (line.rfind("DRAW_RESULT|",0)==0 || line.rfind("DECISION|",0)==0 || line.rfind("ROUND|",0)==0 || line.rfind("GAME|",0)==0 || line.rfind("MATCH|",0)==0) std::cout << line << "\n";
    }
    closesocket(s); WSACleanup(); return 0;
}
