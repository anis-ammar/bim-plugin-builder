using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Tekla.Structures.Plugins;
using Tekla.Structures.Dialog;

namespace MonPlugin
{
    // Classe de données du plugin (obligatoire)
    public class StructuresData
    {
        [StructuresField("dummy")]
        public int Dummy;
    }

    // Form du plugin - hérite de PluginFormBase sans méthode abstraite
    public class MonPluginForm : PluginFormBase
    {
        public MonPluginForm()
        {
            // Form vide, pas de UI nécessaire
            this.Text = "MonPlugin";
            this.Size = new System.Drawing.Size(200, 100);
        }
    }

    // Plugin principal
    [Plugin("MonPlugin")]
    [PluginUserInterface("MonPlugin.MonPluginForm")]
    public class MonPlugin : PluginBase
    {
        private StructuresData _data;

        public MonPlugin(StructuresData data)
        {
            _data = data;
        }

        public override List<InputDefinition> DefineInput()
        {
            return new List<InputDefinition>();
        }

        public override bool Run(List<InputDefinition> input)
        {
            MessageBox.Show(
                "je suis connecté",
                "Tekla Plugin",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            return true;
        }
    }
}
