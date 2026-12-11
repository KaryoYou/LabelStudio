using System;
using LabelStudio.Domain.Common;

namespace LabelStudio.Domain.Models
{
    public abstract class LabelElement : ObservableModel
    {
        private string _name = "元素";
        private double _x;
        private double _y;
        private double _w = 20;
        private double _h = 10;
        private int _rotation;
        private string _id = Guid.NewGuid().ToString("N").Substring(0, 8);

        public string Name { get => _name; set => SetProperty(ref _name, value); }
        public double X { get => _x; set => SetProperty(ref _x, value); }
        public double Y { get => _y; set => SetProperty(ref _y, value); }
        public double W { get => _w; set => SetProperty(ref _w, Math.Max(0.5, value)); }
        public double H { get => _h; set => SetProperty(ref _h, Math.Max(0.5, value)); }
        public int Rotation { get => _rotation; set => SetProperty(ref _rotation, NormalizeRotation(value)); }
        public string Id { get => _id; set => SetProperty(ref _id, value); }

        public bool HitTestMm(double xMm, double yMm)
        {
            return xMm >= X && xMm <= X + W && yMm >= Y && yMm <= Y + H;
        }

        public void MoveTo(double x, double y)
        {
            X = x;
            Y = y;
        }

        public abstract LabelElement CreateCopy();

        protected T CopyBaseTo<T>(T clone) where T : LabelElement
        {
            clone.Name = Name;
            clone.X = X;
            clone.Y = Y;
            clone.W = W;
            clone.H = H;
            clone.Rotation = Rotation;
            clone.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            return clone;
        }

        private static int NormalizeRotation(int value)
        {
            int normalized = value % 360;
            if (normalized < 0) normalized += 360;
            return normalized;
        }
    }
}
