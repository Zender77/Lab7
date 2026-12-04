using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using LibraryBlazorApp.Models;
using LibraryBlazorApp.Services;
using System;
using System.IO;
using System.Linq;

namespace LibraryBlazorApp.Tests
{
    public class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string ContentRootPath { get; set; } = string.Empty;
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "LibraryBlazorApp";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    [TestClass]
    public class LibraryServiceTests
    {
        private string _tempDir = string.Empty;
        private FakeWebHostEnvironment _env = null!;
        private LibraryService _service = null!;
git push
        [TestInitialize]
        public void Setup()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "LibraryTests_" + Guid.NewGuid());
            string dataDir = Path.Combine(_tempDir, "Data");
            Directory.CreateDirectory(dataDir);

            File.WriteAllLines(Path.Combine(dataDir, "Books.csv"), new[]
            {
                "1,The Hobbit,J.R.R. Tolkien,978-0547928227",
                "2,\"Clean Code, A Handbook\",Robert C. Martin,978-0132350884"
            });

            File.WriteAllLines(Path.Combine(dataDir, "Users.csv"), new[]
            {
                "1,Alice Smith,alice@example.com",
                "2,Bob Jones,bob@example.com"
            });

            _env = new FakeWebHostEnvironment { ContentRootPath = _tempDir };
            _service = new LibraryService(_env);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [TestMethod]
        public void ReadBooks_ValidCsvWithQuotedCommas_ParsesAllBooksCorrectly()
        {
            _service.ReadBooks();

            Assert.AreEqual(999, _service.Books.Count);
            Assert.AreEqual("The Hobbit", _service.Books[0].Title);
            Assert.AreEqual("Clean Code, A Handbook", _service.Books[1].Title);
        }

        [TestMethod]
        public void ReadBooks_MissingCsvFile_LeavesBooksEmptyWithoutThrowing()
        {
            File.Delete(Path.Combine(_tempDir, "Data", "Books.csv"));

            _service.ReadBooks();

            Assert.AreEqual(0, _service.Books.Count);
        }

        [TestMethod]
        public void AddBook_ValidBook_AssignsNextIdAndPersistsToCsv()
        {
            var newBook = new Book
            {
                Title = "Dune, Special Edition",
                Author = "Frank Herbert",
                ISBN = "978-0441172719"
            };

            _service.AddBook(newBook);

            Assert.AreEqual(3, newBook.Id);
            Assert.AreEqual(3, _service.Books.Count);

            var reloadedService = new LibraryService(_env);
            Assert.AreEqual(3, reloadedService.Books.Count);
            Assert.AreEqual("Dune, Special Edition", reloadedService.Books.Last().Title);
        }

        [TestMethod]
        public void AddBook_WhenBookListIsEmpty_StartsIdAtOne()
        {
            _service.Books.Clear();
            var firstBook = new Book { Title = "1984", Author = "George Orwell", ISBN = "978-0451524935" };

            _service.AddBook(firstBook);

            Assert.AreEqual(1, firstBook.Id);
            Assert.AreEqual(1, _service.Books.Count);
        }

        [TestMethod]
        public void EditBook_ExistingBook_UpdatesPropertiesAndSaves()
        {
            var updatedBook = new Book
            {
                Id = 1,
                Title = "The Hobbit (Updated)",
                Author = "J.R.R. Tolkien",
                ISBN = "978-0547928227"
            };

            _service.EditBook(updatedBook);

            var book = _service.Books.First(b => b.Id == 1);
            Assert.AreEqual("The Hobbit (Updated)", book.Title);
        }

        [TestMethod]
        public void EditBook_NonExistentId_DoesNotModifyList()
        {
            var nonExistentBook = new Book { Id = 999, Title = "Ghost Book", Author = "Unknown", ISBN = "000" };

            _service.EditBook(nonExistentBook);

            Assert.AreEqual(2, _service.Books.Count);
            Assert.IsFalse(_service.Books.Any(b => b.Id == 999));
        }

        [TestMethod]
        public void DeleteBook_ExistingBook_RemovesFromBooksAndBorrowedBooks()
        {
            _service.BorrowBook(userId: 1, bookId: 1);

            _service.DeleteBook(1);

            Assert.IsFalse(_service.Books.Any(b => b.Id == 1));
            Assert.IsFalse(_service.BorrowedBooks[1].Any(b => b.Id == 1));
        }

        [TestMethod]
        public void DeleteBook_NonExistentId_LeavesCollectionUnchanged()
        {
            int initialCount = _service.Books.Count;

            _service.DeleteBook(999);

            Assert.AreEqual(initialCount, _service.Books.Count);
        }

        [TestMethod]
        public void AddUser_ValidUser_AssignsNextIdAndSaves()
        {
            var newUser = new User { Name = "Charlie Brown", Email = "charlie@example.com" };

            _service.AddUser(newUser);

            Assert.AreEqual(3, newUser.Id);
            Assert.AreEqual(3, _service.Users.Count);
        }

        [TestMethod]
        public void EditUser_ExistingUser_UpdatesUserDetails()
        {
            var updatedUser = new User { Id = 1, Name = "Alice Updated", Email = "newalice@example.com" };

            _service.EditUser(updatedUser);

            var user = _service.Users.First(u => u.Id == 1);
            Assert.AreEqual("Alice Updated", user.Name);
            Assert.AreEqual("newalice@example.com", user.Email);
        }

        [TestMethod]
        public void DeleteUser_ExistingUser_RemovesUserAndClearsBorrowedRecords()
        {
            _service.BorrowBook(userId: 1, bookId: 1);

            _service.DeleteUser(1);

            Assert.IsFalse(_service.Users.Any(u => u.Id == 1));
            Assert.IsFalse(_service.BorrowedBooks.ContainsKey(1));
        }

        [TestMethod]
        public void BorrowBook_ValidUserAndAvailableBook_ReturnsTrueAndRecordsLoan()
        {
            int userId = 1;
            int bookId = 2;

            bool result = _service.BorrowBook(userId, bookId);

            Assert.IsTrue(result);
            Assert.IsTrue(_service.BorrowedBooks.ContainsKey(userId));
            Assert.IsTrue(_service.BorrowedBooks[userId].Any(b => b.Id == bookId));
        }

        [TestMethod]
        public void BorrowBook_BookAlreadyBorrowedByAnotherUser_ReturnsFalse()
        {
            _service.BorrowBook(userId: 1, bookId: 1);

            bool secondBorrowResult = _service.BorrowBook(userId: 2, bookId: 1);

            Assert.IsFalse(secondBorrowResult);
            Assert.IsFalse(_service.BorrowedBooks.ContainsKey(2));
        }

        [TestMethod]
        public void BorrowBook_InvalidUserIdOrBookId_ReturnsFalse()
        {
            int invalidUserId = 999;
            int invalidBookId = 888;

            bool badUserResult = _service.BorrowBook(invalidUserId, bookId: 1);
            bool badBookResult = _service.BorrowBook(userId: 1, invalidBookId);

            Assert.IsFalse(badUserResult);
            Assert.IsFalse(badBookResult);
        }

        [TestMethod]
        public void ReturnBook_BorrowedBook_RemovesBookAndAllowsReborrowing()
        {
            _service.BorrowBook(userId: 1, bookId: 1);

            _service.ReturnBook(userId: 1, bookId: 1);
            bool canReborrow = _service.BorrowBook(userId: 2, bookId: 1);

            Assert.AreEqual(0, _service.BorrowedBooks[1].Count);
            Assert.IsTrue(canReborrow);
        }

        [TestMethod]
        public void ReturnBook_UserHasNoBorrowedBooks_DoesNotThrow()
        {
            int userWithNoBooks = 2;

            _service.ReturnBook(userWithNoBooks, bookId: 1);

            Assert.IsFalse(_service.BorrowedBooks.ContainsKey(userWithNoBooks));
        }
    }
}