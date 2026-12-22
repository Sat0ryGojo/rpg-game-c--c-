#include <iostream>
#include <Windows.h>
#include <string>

class character {
private:
    std::string name = "Hero";
    int hp = 100;
    int maxHp = 100;
    int armor = 50;
    int maxArmor = 50;

public:
    void SetName(const std::string& newName) {
        if (!newName.empty()) {
            name = newName;
        }
    }

    void stats() const {
        std::cout << name << " | armor = " << armor << " hp = " << hp << "\n";
    }

    void heal() {
        hp += 10;
        armor += 5;
        if (hp > maxHp) hp = maxHp;
        if (armor > maxArmor) armor = maxArmor;
    }

    void takeDamage(int dmg) {
        if (armor > 0) {
            int absorbed = dmg / 2;
            armor -= absorbed;
            if (armor < 0) {
                dmg += -armor;
                armor = 0;
            }
            dmg -= absorbed;
        }
        hp -= dmg;
        if (hp < 0) hp = 0;
    }

    int getHp() const { return hp; }
    int getArmor() const { return armor; }
};

class monster {
private:
    std::string nameM;
    int hp;

public:
    monster(std::string n, int h) : nameM(std::move(n)), hp(h) {}
    void takeDamage(int dmg) { hp = (hp - dmg < 0) ? 0 : hp - dmg; }
    bool isAlive() const { return hp > 0; }
};

int main() {
    SetConsoleCP(65001);
    SetConsoleOutputCP(65001);
    character hero;
    hero.SetName("Ranger");
    hero.stats();
    return 0;
}