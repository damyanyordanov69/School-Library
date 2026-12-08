namespace SchoolLibrary.Core.Services;

/// <summary>Грешка от бизнес правило или валидация. Съобщението е предназначено за потребителя.</summary>
public class LibraryException : Exception
{
    public LibraryException(string message) : base(message) { }
}
