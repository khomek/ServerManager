namespace ServerManager.Domain.Enums;

public enum ServerStatus
{
    Available = 0,  // Свободен, можно арендовать сразу
    Starting = 1,   // Включается (5 минут)
    Rented = 2      // Арендован
}