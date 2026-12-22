#include <iostream>
#include <Windows.h>
#include <string>

class character {
    private:
    std::string name;
    int hp = 100;
    int armor = 50;
    public:
void SetName(const std::string &NewName){
    if(!NewName.empty()){name = NewName;}
}
void stats(int &hp, int &armor){std::cout << "armor = " << armor << " hp = " << hp << "\n";}

void heal(int &hp, int &armor){
    hp += 10; armor += 5;
    if(hp >= 100){hp = 100;}
    if(armor >= 50){armor = 50;}
}
};
class monster{
    private:
    std::string nameM;
    int hp;
    public:
    monster(std::string n, int h) {
        nameM = n;
        hp = h;
    }    
};

int main(){
    SetConsoleCP(65001);
    SetConsoleOutputCP(65001);
    std::string NewName;
    return 0;
}