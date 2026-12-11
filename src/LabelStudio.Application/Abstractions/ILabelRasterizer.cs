using System.Collections.Generic;
using LabelStudio.Domain.Models;

namespace LabelStudio.Application.Abstractions
{
    public interface ILabelRasterizer
    {
        byte[] RenderPng(LabelTemplate template, IReadOnlyDictionary<string, string> data, double pixelsPerMm);
    }
}
