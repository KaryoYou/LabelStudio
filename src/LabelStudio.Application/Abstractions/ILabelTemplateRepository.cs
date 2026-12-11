using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Abstractions
{
    public interface ILabelTemplateRepository
    {
        LabelTemplate Load(string filePath);
        void Save(LabelTemplate template, string filePath);
        LabelElement CloneElement(LabelElement element);
    }
}
