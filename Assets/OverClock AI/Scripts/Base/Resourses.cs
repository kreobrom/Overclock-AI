using UnityEngine;
using TMPro;

public class Resourses : MonoBehaviour
{
    //обратить внимание: Переменные с большой буквы, а их визуализация с маленькой

    [Header("Название ИИ")]
    public string AIName = "CoolAI";

    [Header("Пользователи")]
    public int Users = 0;
    public int MaxUsers = 0;

    [Header("Материальные ресурсы")]
    public int Money = 0;
    public int XP = 0;

    [Header("Объекты на сервере")]
    public int Server = 0;
    public int MaxServers = 0;
    public int GenLevel = 0;

    [Header("День и налог")]
    public int Debt = 40000;
    public int DayPayment = 1;
    public int Day = 1;

    [Header("ИИ")]
    public bool IsText = false;
    public bool IsPicture = false;
    public bool IsVideo = false;

    [Header("Визуализация")]
    public TMPro.TextMeshPro users; // Вид: users + ' / ' + MaxUsers
    public TMPro.TextMeshPro aiName; // Вид: AiName
    public TMPro.TextMeshPro money; //Вид: "Баланс: " + "Money"
    public TMPro.TextMeshPro servers; //Вид: server/maxserver
    public TMPro.TextMeshPro debt; //Вид: "Долг: " + Debt + "$" + '/n'
                                   //     "Текущая плата: " + DayPayment + "$"
    public TMPro.TextMeshPro day; //Вид: "День " + day; 
    public TMPro.TMP_Text xp; // Вид: "Очки опыта: " + XP;
}