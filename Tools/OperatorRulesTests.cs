using System;
using Rhodes;
public static class OperatorRulesTests {
    public static void Run() {
        void Require(bool v,string m){if(!v)throw new Exception("FAIL new operator: "+m);}
        void Near(float a,float b,string m)=>Require(Math.Abs(a-b)<.001f,m);
        Require(OperatorRules.Identify("char_017_huang")==OperatorIdentity.Blaze,"Blaze has own identity");
        Require(OperatorRules.Identify("char_340_shwaz")==OperatorIdentity.Schwarz,"Schwarz has own identity");
        Require(OperatorRules.Identify("char_2013_cerber")==OperatorIdentity.Ceobe,"Ceobe has own identity");
        Require(OperatorRules.Identify("char_172_svrash")==OperatorIdentity.SilverAsh,"legacy identity preserved");
        Require(OperatorRules.Identify("char_103_angel")!=OperatorRules.Identify("char_340_shwaz"),"same job does not share identity");
        Near(0,OperatorRules.BlazeRamp(10,10),"Blaze starts S3 unboosted");
        Near(.4f,OperatorRules.BlazeRamp(5,10),"Blaze ramps over duration");
        Near(.8f,OperatorRules.BlazeRamp(0,10),"Blaze reaches full ramp");
        Require(OperatorRules.SchwarzCritical(false,false,true,.9999f),"Schwarz S3 guarantees critical");
        Require(!OperatorRules.SchwarzCritical(false,false,false,.2f),"normal crit boundary");
        Require(OperatorRules.SchwarzCritical(true,true,false,.79f),"S1 enhanced probability takes precedence");
        Near(400,OperatorRules.CeobeBonus(1000),"Ceobe additional damage uses target defense");
        Near(0,OperatorRules.CeobeBonus(-1),"bonus cannot heal a target");
        Near(1.6f*.33f/1.08f,OperatorRules.CeobeInterval(1.6f,true),"Ceobe S2 multiplies base interval and isolation attack speed");
        Near(2,OperatorRules.SchwarzInterval(1.6f,true),"Schwarz S3 adds .4 seconds");
        Console.WriteLine("PASS: 15 distinct operator identity, ramp, probability and interval checks.");
    }
}
