#nullable disable

namespace OfflineDaoc.Launcher;

partial class SettingsActionBar
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this._layout = new System.Windows.Forms.TableLayoutPanel();
        this._message = new System.Windows.Forms.Label();
        this._actions = new System.Windows.Forms.FlowLayoutPanel();
        this._detail = new System.Windows.Forms.ToolTip(this.components);
        this._layout.SuspendLayout();
        this.SuspendLayout();
        //
        // _layout
        //
        this._layout.BackColor = System.Drawing.Color.Transparent;
        this._layout.ColumnCount = 2;
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._layout.Controls.Add(this._message, 0, 0);
        this._layout.Controls.Add(this._actions, 1, 0);
        this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._layout.Location = new System.Drawing.Point(20, 10);
        this._layout.Margin = new System.Windows.Forms.Padding(0);
        this._layout.Name = "_layout";
        this._layout.RowCount = 1;
        this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._layout.Size = new System.Drawing.Size(760, 40);
        this._layout.TabIndex = 0;
        //
        // _message
        //
        this._message.AccessibleRole = System.Windows.Forms.AccessibleRole.StaticText;
        this._message.Dock = System.Windows.Forms.DockStyle.Fill;
        this._message.Font = new System.Drawing.Font("Georgia", 8.5F, System.Drawing.FontStyle.Italic);
        this._message.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
        this._message.Name = "_message";
        this._message.Size = new System.Drawing.Size(400, 40);
        this._message.TabIndex = 0;
        this._message.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        this._message.TextChanged += new System.EventHandler(this.Message_TextChanged);
        //
        // _actions
        //
        this._actions.Anchor = System.Windows.Forms.AnchorStyles.Right;
        this._actions.AutoSize = true;
        this._actions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._actions.BackColor = System.Drawing.Color.Transparent;
        this._actions.Margin = new System.Windows.Forms.Padding(0);
        this._actions.Name = "_actions";
        this._actions.Size = new System.Drawing.Size(0, 0);
        this._actions.TabIndex = 1;
        this._actions.WrapContents = false;
        this._actions.SizeChanged += new System.EventHandler(this.Actions_SizeChanged);
        //
        // SettingsActionBar
        //
        this.Controls.Add(this._layout);
        this.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.Name = "SettingsActionBar";
        this.Padding = new System.Windows.Forms.Padding(20, 10, 20, 10);
        this.Size = new System.Drawing.Size(800, 60);
        this._layout.ResumeLayout(false);
        this._layout.PerformLayout();
        this.ResumeLayout(false);
    }

    private System.Windows.Forms.TableLayoutPanel _layout;
    private System.Windows.Forms.Label _message;
    private System.Windows.Forms.FlowLayoutPanel _actions;
    private System.Windows.Forms.ToolTip _detail;
}
