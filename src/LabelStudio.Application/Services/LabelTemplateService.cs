using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;
using LabelStudio.Domain.Services;

namespace LabelStudio.Application.Services
{
    public sealed class LabelTemplateService
    {
        private readonly ILabelTemplateRepository _repository;

        public LabelTemplateService(ILabelTemplateRepository repository)
        {
            _repository = repository;
        }

        public LabelTemplate CreateBlank() => DefaultTemplates.CreateBlank();
        public LabelTemplate CreateSample() => DefaultTemplates.CreateL30Sample();
        public LabelTemplate Load(string filePath) => _repository.Load(filePath);
        public void Save(LabelTemplate template, string filePath) => _repository.Save(template, filePath);
        public LabelElement CloneElement(LabelElement element) => _repository.CloneElement(element);
    }
}
