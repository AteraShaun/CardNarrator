using System.Collections.Generic;
using NUnit.Framework;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class HazardCsvParserTests
    {
        const string Header = "card_id,scope,threshold,probability,consume,output,effect_type,effect_param\n";

        [Test]
        public void ParsesValidRows()
        {
            var text = Header
                + "3,pile,1,10,1,,death,bleed_death\n"
                + "5,pile,1,10,1,\"5 6\",subtitle,命运向你微笑。\n"
                + "7,global,1,100,0,,victory,revenge_done\n";
            var hazards = new HazardCsvParser().Parse(text);
            Assert.AreEqual(3, hazards.Count);
            Assert.AreEqual(HazardScope.Pile, hazards[0].Scope);
            Assert.IsTrue(hazards[0].ConsumeOne);
            CollectionAssert.AreEqual(new List<int> { 5, 6 }, hazards[1].Outputs);
            Assert.AreEqual("命运向你微笑。", hazards[1].Effects[0].Parameter);
            Assert.AreEqual(HazardScope.Global, hazards[2].Scope);
            Assert.AreEqual(100, hazards[2].Probability);
        }

        [Test]
        public void RejectsBadScopeThresholdAndConsume()
        {
            Assert.Throws<ImportException>(() => new HazardCsvParser().Parse(
                Header + "3,everywhere,1,10,1,,death,ok\n"));
            Assert.Throws<ImportException>(() => new HazardCsvParser().Parse(
                Header + "3,pile,0,10,1,,death,ok\n"));
            Assert.Throws<ImportException>(() => new HazardCsvParser().Parse(
                Header + "3,pile,1,10,x,,death,ok\n"));
        }

        [Test]
        public void RejectsMissingEffectParam()
        {
            Assert.Throws<ImportException>(() => new HazardCsvParser().Parse(
                Header + "3,pile,1,10,1,,death\n"));
        }

        [Test]
        public void DatabaseRejectsUnknownHazardCardAndEnding()
        {
            const string cards = "id,name,image,description\n0,a,,\n1,b,,\n";
            const string endings = "id,text,background_key\nok_end,text,death_red\n";
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                cards, "input,output,probability\n", Header + "9,pile,1,10,1,,death,ok_end\n", "", endings));
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                cards, "input,output,probability\n", Header + "1,pile,1,10,1,,death,missing\n", "", endings));
        }
    }
}
