using UnityEngine;

public class Server : MonoBehaviour
{
    public int users = 200;

    private Resourses res;

    private void Awake()
    {
        res = GameObject.Find("BaseRoom").GetComponent<Resourses>();
    }

    // сервер учитывается, пока его модель активна: установка добавляет слот и ёмкость,
    // удаление после провала починки — возвращает. Awake для этого не годится: он срабатывает один раз,
    // и повторная установка на ту же клетку не посчиталась бы
    private void OnEnable()
    {
        if (res == null) return;

        res.MaxUsers += users;
        res.Server++;
    }

    private void OnDisable()
    {
        if (res == null) return;

        res.MaxUsers -= users;
        res.Server--;
    }
}
