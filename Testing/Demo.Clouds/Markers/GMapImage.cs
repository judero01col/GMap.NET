using System.Drawing;
using GMap.NET.WindowsForms;

namespace CloudsDemo
{
    public class GMapImage : GMapMarker
    {
        private Image image;

        public Image Image
        {
            get
            {
                return image;
            }
            set
            {
                image = value;
                if (image != null)
                {
                    Size = new Size(image.Width, image.Height);
                }
            }
        }

        public GMapImage(GMap.NET.Geometry.PointLatLng p)
            : base(p)
        {
            DisableRegionCheck = true;
            IsHitTestVisible = false;
        }

        public override void OnRender(Graphics g)
        {
            if (image == null)
                return;

            g.DrawImage(image, LocalPosition.X, LocalPosition.Y, Size.Width, Size.Height);
        }
    }
}
