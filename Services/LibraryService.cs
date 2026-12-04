namespace LibraryBlazorApp.Services;

using System.Text.RegularExpressions;
using LibraryBlazorApp.Models;

public class LibraryService
{
    private readonly string _booksPath;
    private readonly string _usersPath;

    public List<Book> Books { get; private set; } = new();
    public List<User> Users { get; private set; } = new();
    public Dictionary<int, List<Book>> BorrowedBooks { get; private set; } = new();

    public LibraryService(IWebHostEnvironment env)
    {
        string baseDir = env.ContentRootPath;
        _booksPath = Path.Combine(baseDir, "Data", "Books.csv");
        _usersPath = Path.Combine(baseDir, "Data", "Users.csv");

        ReadBooks();
        ReadUsers();
    }

    // --- Books ---
    public void ReadBooks()
    {
        Books.Clear();
        if (!File.Exists(_booksPath)) return;

        // Matches commas outside of quotation marks
        var csvSplitRegex = new Regex(",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)");

        foreach (var line in File.ReadAllLines(_booksPath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = csvSplitRegex.Split(line);
            if (parts.Length >= 4 && int.TryParse(parts[0].Trim(), out int id))
            {
                Books.Add(new Book
                {
                    Id = id,
                    Title = parts[1].Trim(' ', '"'),
                    Author = parts[2].Trim(' ', '"'),
                    ISBN = parts[3].Trim(' ', '"')
                });
            }
        }
    }

    private void SaveBooks()
    {
        var lines = Books.Select(b =>
        {
            string formattedTitle = b.Title.Contains(',') ? $"\"{b.Title}\"" : b.Title;
            return $"{b.Id},{formattedTitle},{b.Author},{b.ISBN}";
        });
        File.WriteAllLines(_booksPath, lines);
    }

    public void AddBook(Book book)
    {
        book.Id = Books.Count > 0 ? Books.Max(b => b.Id) + 1 : 1;
        Books.Add(book);
        SaveBooks();
    }

    public void EditBook(Book updatedBook)
    {
        var index = Books.FindIndex(b => b.Id == updatedBook.Id);
        if (index != -1)
        {
            Books[index] = updatedBook;
            SaveBooks();
        }
    }

    public void DeleteBook(int id)
    {
        Books.RemoveAll(b => b.Id == id);
        foreach (var list in BorrowedBooks.Values)
        {
            list.RemoveAll(b => b.Id == id);
        }
        SaveBooks();
    }

    // --- Users ---
    public void ReadUsers()
    {
        Users.Clear();
        if (!File.Exists(_usersPath)) return;

        foreach (var line in File.ReadAllLines(_usersPath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(',');
            if (parts.Length >= 3 && int.TryParse(parts[0].Trim(), out int id))
            {
                Users.Add(new User
                {
                    Id = id,
                    Name = parts[1].Trim(),
                    Email = parts[2].Trim()
                });
            }
        }
    }

    private void SaveUsers()
    {
        var lines = Users.Select(u => $"{u.Id},{u.Name},{u.Email}");
        File.WriteAllLines(_usersPath, lines);
    }

    public void AddUser(User user)
    {
        user.Id = Users.Count > 0 ? Users.Max(u => u.Id) + 1 : 1;
        Users.Add(user);
        SaveUsers();
    }

    public void EditUser(User updatedUser)
    {
        var index = Users.FindIndex(u => u.Id == updatedUser.Id);
        if (index != -1)
        {
            Users[index] = updatedUser;
            SaveUsers();
        }
    }

    public void DeleteUser(int id)
    {
        Users.RemoveAll(u => u.Id == id);
        BorrowedBooks.Remove(id);
        SaveUsers();
    }

    // --- Borrow / Return ---
    public bool BorrowBook(int userId, int bookId)
    {
        var book = Books.FirstOrDefault(b => b.Id == bookId);
        var user = Users.FirstOrDefault(u => u.Id == userId);
        if (book == null || user == null) return false;

        bool isBorrowed = BorrowedBooks.Values.Any(list => list.Any(b => b.Id == bookId));
        if (isBorrowed) return false;

        if (!BorrowedBooks.ContainsKey(userId))
        {
            BorrowedBooks[userId] = new List<Book>();
        }

        BorrowedBooks[userId].Add(book);
        return true;
    }

    public void ReturnBook(int userId, int bookId)
    {
        if (BorrowedBooks.TryGetValue(userId, out var list))
        {
            list.RemoveAll(b => b.Id == bookId);
        }
    }
}