using System.Collections.Generic;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Services
{
    public sealed class LabelPreviewService
    {
        private readonly ILabelRasterizer _rasterizer;

        public LabelPreviewService(ILabelRasterizer rasterizer)
        {
            _rasterizer = rasterizer;
        }

        public byte[] RenderPng(LabelTemplate template, IReadOnlyDictionary<string, string> data, double pixelsPerMm)
        {
            return _rasterizer.RenderPng(template, data, pixelsPerMm);
        }
    }
}
