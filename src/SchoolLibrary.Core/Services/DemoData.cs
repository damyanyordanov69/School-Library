namespace SchoolLibrary.Core.Services;

/// <summary>Демонстрационни данни за защитата. Зареждат се само в празна база.</summary>
public static class DemoData
{
    public static bool Seed(LibraryService service)
    {
        if (service.SearchBooks(null).Count > 0 || service.GetReaders().Count > 0)
            return false;

        var b1 = service.AddBook("Под игото", "Иван Вазов", "9789540900001", 1894);
        var b2 = service.AddBook("Железният светилник", "Димитър Димов", null, 1952);
        var b3 = service.AddBook("Тютюн", "Димитър Димов", null, 1951);
        var b4 = service.AddBook("Hamlet", "William Shakespeare", null, 1603);

        service.AddCopy(b1.Id, "PI-001");
        service.AddCopy(b1.Id, "PI-002");
        service.AddCopy(b2.Id, "ZS-001");
        service.AddCopy(b3.Id, "TY-001");
        service.AddCopy(b4.Id, "HM-001");

        service.AddReader("R0001", "Мария Иванова", "10А");
        service.AddReader("R0002", "Георги Петров", "11Б");
        service.AddReader("R0003", "Елена Стоянова", "9В");
        return true;
    }
}
