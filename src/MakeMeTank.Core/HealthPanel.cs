using System;
using System.Collections.Generic;
using System.IO;

namespace MakeMeTank.Core
{
    public sealed class SaveResult
    {
        public List<BodyPart> Invalid = new List<BodyPart>();   // not a number: old value kept
        public List<BodyPart> Corrected = new List<BodyPart>(); // number was changed to fit 1..5000
        public string Error;                                    // could not write the file
        public string ApplyError;                               // game not ready or hookup failed
        public bool Applied;
        public bool Ok => Invalid.Count == 0 && Error == null && Applied;
    }

    /// <summary>The logic behind the character-screen panel: input text, Save, Make default and the
    /// "Apply default health" check box. The UI only shows the state and calls these methods.</summary>
    public sealed class HealthPanel
    {
        private readonly string _file;
        private readonly IHealthApplier _applier;
        private readonly LogOnce _log;
        private readonly Dictionary<BodyPart, string> _inputs = new Dictionary<BodyPart, string>();

        public HealthValues Values { get; private set; } = new HealthValues();
        public bool FileWasDamaged { get; private set; }

        /// <summary>The check box. While on, vanilla health is applied and the custom Values are only kept.</summary>
        public bool ApplyDefault { get; private set; }

        /// <summary>How much HP a med should give the player's limb. With custom health, one use fills it.
        /// With "Apply default health" ticked, the game's own amount is kept.</summary>
        public double HealAmount(double current, double max, double vanillaAmount) =>
            ApplyDefault ? vanillaAmount : Math.Max(0, max - current);

        /// <summary>What the character should have right now.</summary>
        public HealthValues Effective => ApplyDefault ? new HealthValues() : Values;

        public HealthPanel(string filePath, IHealthApplier applier, Action<string> log)
        {
            _file = filePath; _applier = applier; _log = new LogOnce(log);
            RefreshInputs();
        }

        public string GetInput(BodyPart part) => _inputs[part];
        public void SetInput(BodyPart part, string text) => _inputs[part] = text ?? "";

        /// <summary>Reads the saved file. Missing file: vanilla. Damaged file: log, run on vanilla, leave the file alone.</summary>
        public void Load()
        {
            var loaded = HealthValuesFile.Load(_file, out string error, out bool applyDefault);
            if (error != null) { FileWasDamaged = true; _log.Write("Could not read saved health: " + error); }
            Values = loaded ?? new HealthValues();
            ApplyDefault = applyDefault;
            RefreshInputs();
        }

        /// <summary>Applies the current health again (for example at raid start).</summary>
        public bool Reapply()
        {
            bool ok = _applier.Apply(Effective, out string err);
            if (!ok) _log.Write("Could not apply health: " + err);
            return ok;
        }

        /// <summary>Ticking or unticking takes effect at once. Custom values and text in the boxes are not changed.</summary>
        public SaveResult SetApplyDefault(bool on)
        {
            var result = new SaveResult();
            ApplyDefault = on;
            PersistAndApply(result);
            return result;
        }

        public SaveResult Save()
        {
            var result = new SaveResult();
            var next = new HealthValues();
            foreach (BodyPart p in Enum.GetValues(typeof(BodyPart)))
            {
                if (!HealthLimits.TryParse(_inputs[p], out int v)) { result.Invalid.Add(p); next[p] = Values[p]; continue; }
                if (!int.TryParse(_inputs[p].Trim(), out int raw) || raw != v) result.Corrected.Add(p);
                next[p] = v;
            }
            Commit(next, result);
            return result;
        }

        public SaveResult MakeDefault()
        {
            var result = new SaveResult();
            var vanilla = new HealthValues();
            Commit(vanilla, result);
            return result;
        }

        private void Commit(HealthValues next, SaveResult result)
        {
            Values = next;
            RefreshInputs();
            PersistAndApply(result);
        }

        private void PersistAndApply(SaveResult result)
        {
            try
            {
                if (FileWasDamaged && File.Exists(_file))
                {
                    File.Copy(_file, _file + ".bad", true); // keep the damaged file instead of silently losing it
                    FileWasDamaged = false;
                }
                HealthValuesFile.Save(_file, Values, ApplyDefault);
            }
            catch (Exception ex) { result.Error = ex.Message; _log.Write("Could not save health: " + ex.Message); }

            result.Applied = _applier.Apply(Effective, out string err);
            if (!result.Applied) { result.ApplyError = err; _log.Write("Could not apply health: " + err); }
        }

        private void RefreshInputs()
        {
            foreach (BodyPart p in Enum.GetValues(typeof(BodyPart)))
                _inputs[p] = Values[p].ToString();
        }
    }
}
