using System;
namespace Rhodes {
    public enum OperatorIdentity { SilverAsh, Exusiai, Eyjafjalla, Weedy, Blaze, Schwarz, Ceobe, Unknown }
    public static class OperatorRules {
        public static OperatorIdentity Identify(string id) {
            switch(id) {
                case "char_172_svrash":return OperatorIdentity.SilverAsh;
                case "char_103_angel":return OperatorIdentity.Exusiai;
                case "char_180_amgoat":return OperatorIdentity.Eyjafjalla;
                case "char_400_weedy":return OperatorIdentity.Weedy;
                case "char_017_huang":return OperatorIdentity.Blaze;
                case "char_340_shwaz":return OperatorIdentity.Schwarz;
                case "char_2013_cerber":return OperatorIdentity.Ceobe;
                default:return OperatorIdentity.Unknown;
            }
        }
        public static float BlazeRamp(float remaining,float duration)=>.8f*Math.Max(0,Math.Min(1,1-remaining/Math.Max(.01f,duration)));
        public static bool SchwarzCritical(bool first,bool second,bool third,float roll)=>roll<(third?1:first?.8f:second?.5f:.2f);
        public static float CeobeBonus(float defense)=>Math.Max(0,defense)*.4f;
        public static float CeobeInterval(float interval,bool second)=>(second?interval*.33f:interval)/1.08f;
        public static float SchwarzInterval(float interval,bool third)=>interval+(third?.4f:0);
    }
}
