using System;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace iCAD
{
    public class MonApplication : IExternalApplication
    {
        private static readonly string _asm  = typeof(MonApplication).Assembly.Location;
        private static readonly string _root = @"X:\C\PRG02_REVIT\";

        // ── ICÔNES ────────────────────────────────────────────────
        private static readonly string ICO_ICAD     = _root + "iCAD.png";
        private static readonly string ICO_CONNECTER = _root + "iCAD.png";
        private static readonly string ICO_OUTIL     = _root + "iCAD.png";
        // ajoute ici une ligne par icône

        private BitmapImage GetIcon(string path)
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = new Uri(path, UriKind.Absolute);
            img.EndInit();
            img.Freeze();
            return img;
        }

        private PushButtonData MakeButton(string id, string label, string cmdClass, string ico)
        {
            var btn = new PushButtonData(id, label, _asm, cmdClass);
            btn.LargeImage = GetIcon(ico);
            btn.Image      = GetIcon(ico);
            return btn;
        }

        public Result OnStartup(UIControlledApplication app)
        {
            app.CreateRibbonTab("iCAD");
            RibbonPanel panel = app.CreateRibbonPanel("iCAD", "Outils");

            // ── BOUTONS ───────────────────────────────────────────
            panel.AddItem(MakeButton("Bouton1", "Connecter", "iCAD.CmdConnecter", ICO_CONNECTER));
            panel.AddItem(MakeButton("Bouton2", "Mon Outil", "iCAD.CmdMonOutil",  ICO_OUTIL));
            // panel.AddItem(MakeButton("Bouton3", "Nouveau", "iCAD.CmdNouveau",  ICO_ICAD));

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app) => Result.Succeeded;
    }
}