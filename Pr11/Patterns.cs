using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Pr11
{
    public class DocumentItem
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string Extension { get; set; }
    }

    public interface IDocumentReader
    {
        string ReadContent(string filePath);
        void WriteContent(string filePath, string content);
        void DeleteFile(string filePath);
    }

    public class RealDocumentReader : IDocumentReader
    {
        public string ReadContent(string filePath)
        {
            return File.ReadAllText(filePath);
        }

        public void WriteContent(string filePath, string content)
        {
            File.WriteAllText(filePath, content);
        }

        public void DeleteFile(string filePath)
        {
            File.Delete(filePath);
        }
    }

    // proxy
    public class DocumentAccessProxy : IDocumentReader
    {
        private readonly IDocumentReader _realReader;
        private readonly string _role;

        public DocumentAccessProxy(IDocumentReader realReader, string role)
        {
            _realReader = realReader;
            _role = role;
        }

        public string ReadContent(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLower();

            bool hasAccess = false;
            if (_role == "Editor")
                hasAccess = (ext == ".txt" || ext == ".md");
            else 
                hasAccess = (ext == ".txt");

            if (!hasAccess)
                throw new UnauthorizedAccessException(
                    $"Доступ запрещен! Роль '{_role}' не может открывать файлы '{ext}'.");

            return _realReader.ReadContent(filePath);
        }

        public void WriteContent(string filePath, string content)
        {
            string ext = Path.GetExtension(filePath).ToLower();

            if (_role != "Editor")
                throw new UnauthorizedAccessException("Запись разрешена только в режиме 'Редактор'.");

            if (ext != ".txt")
                throw new UnauthorizedAccessException("Редактирование разрешено только для файлов .txt");

            _realReader.WriteContent(filePath, content);
        }

        public void DeleteFile(string filePath)
        {
            if (_role != "Editor")
                throw new UnauthorizedAccessException("Удаление разрешено только в режиме 'Редактор'.");

            _realReader.DeleteFile(filePath);
        }
    }

    // facade
    public class DocumentFacade
    {
        private string _currentRole;
        private IDocumentReader _proxyReader;

        public DocumentFacade()
        {
            _currentRole = "Guest";
            CreateProxy();
        }

        private void CreateProxy()
        {
            _proxyReader = new DocumentAccessProxy(new RealDocumentReader(), _currentRole);
        }

        public void SetUserRole(string role)
        {
            _currentRole = role;
            CreateProxy();
        }

        public List<DocumentItem> GetAvailableDocuments(string folderPath)
        {
            var list = new List<DocumentItem>();

            if (!Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("Папка не найдена.");

            var files = Directory.GetFiles(folderPath, "*.*")
                                 .Where(f => f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
                                             f.EndsWith(".md", StringComparison.OrdinalIgnoreCase));

            foreach (var file in files)
            {
                list.Add(new DocumentItem
                {
                    FileName = Path.GetFileName(file),
                    FullPath = file,
                    Extension = Path.GetExtension(file).ToLower()
                });
            }

            return list;
        }

        public string ReadDocument(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("Файл не выбран.");

            return _proxyReader.ReadContent(filePath);
        }

        public void SaveDocument(string filePath, string content)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("Файл не выбран.");

            _proxyReader.WriteContent(filePath, content);
        }

        public void DeleteDocument(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("Файл не выбран.");

            _proxyReader.DeleteFile(filePath);
        }
    }
}
