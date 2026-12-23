using Godot;

public partial class Game
{
    static Color BuildTint(int id)=>Run.Family(id) switch
    {
        0=>new("ff8973"),1=>new("8dd8a6"),2=>new("86bdf4"),3=>new("d9a5ef"),
        4=>new("eda964"),5=>new("ced1ba"),_=>new("edcb83")
    };
}
