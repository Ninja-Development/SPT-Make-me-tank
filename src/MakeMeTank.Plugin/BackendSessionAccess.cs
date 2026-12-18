#if GAME
using System;
using System.Reflection;
using EFT;

namespace MakeMeTank.Plugin
{
    // spt-reflection.dll is not referenced at compile time (see csproj for why), so
    // SPT.Reflection.Utils.PatchConstants is looked up by name instead.
    internal static class BackendSessionAccess
    {
        private static PropertyInfo _backEndSessionProperty;
        private static bool _lookupFailed;

        public static Profile GetProfile(out string error)
        {
            if (!_lookupFailed && _backEndSessionProperty == null)
            {
                try
                {
                    Type patchConstants = Type.GetType("SPT.Reflection.Utils.PatchConstants, spt-reflection", throwOnError: false);
                    _backEndSessionProperty = patchConstants?.GetProperty("BackEndSession", BindingFlags.Public | BindingFlags.Static);
                    if (_backEndSessionProperty == null) _lookupFailed = true;
                }
                catch
                {
                    _lookupFailed = true;
                }
            }

            if (_backEndSessionProperty == null)
            {
                error = "Could not find SPT.Reflection.Utils.PatchConstants.BackEndSession.";
                return null;
            }

            try
            {
                IProfileSession session = _backEndSessionProperty.GetValue(null) as IProfileSession;
                if (session == null)
                {
                    error = "No backend session yet.";
                    return null;
                }
                error = null;
                return session.Profile;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }
    }
}
#endif
