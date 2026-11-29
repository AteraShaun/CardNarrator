using System.Collections.Generic;
using NUnit.Framework;
using CardNarrator.Core;

namespace CardNarrator.Core.Tests
{
    public class CsvParserTests
    {
        const string Cards = "id,name,image,description\n0,手枪,,\"一把危险的武器，能夺人性命。\"\n1,敌人,,你的仇敌。";

        [Test]
        public void ParsesQuotedFieldsWithCommas()
        {
            var fields = Csv.ParseLine("\"0,1\",x,\"a，b\"");
            Assert.AreEqual(3, fields.Length);
            Assert.AreEqual("0,1", fields[0]);
            Assert.AreEqual("a，b", fields[2]);
        }

        [Test]
        public void CardParserSkipsHeaderAndParsesRows()
        {
            var cards = new CardCsvParser().Parse(Cards);
            Assert.AreEqual(2, cards.Count);
            Assert.AreEqual(0, cards[0].Id);
            Assert.AreEqual("手枪", cards[0].Name);
            Assert.AreEqual("一把危险的武器，能夺人性命。", cards[0].Description);
        }

        [Test]
        public void CardParserRejectsDuplicateIds()
        {
            var text = "id,name,image,description\n0,a,,\n0,b,,\n";
            Assert.Throws<ImportException>(() => new CardCsvParser().Parse(text));
        }

        [Test]
        public void RecipeParserParsesEffectsAndPercent()
        {
            var text = "input,output,probability,effects\n\"0 1\",\"2 3\",100%,\"sound shot.wav\",\"subtitle 命中\"\n";
            var recipes = new RecipeCsvParser().Parse(text);
            Assert.AreEqual(1, recipes.Count);
            Assert.AreEqual(100, recipes[0].Probability);
            CollectionAssert.AreEqual(new List<int> { 0, 1 }, recipes[0].Inputs);
            CollectionAssert.AreEqual(new List<int> { 2, 3 }, recipes[0].Outputs);
            Assert.AreEqual(2, recipes[0].Effects.Count);
            Assert.AreEqual("sound", recipes[0].Effects[0].Type);
            Assert.AreEqual("shot.wav", recipes[0].Effects[0].Parameter);
            Assert.AreEqual("命中", recipes[0].Effects[1].Parameter);
        }

        [Test]
        public void RecipeParserRejectsProbabilityOutOfRange()
        {
            var text = "input,output,probability\n0,null,150\n";
            Assert.Throws<ImportException>(() => new RecipeCsvParser().Parse(text));
        }

        [Test]
        public void RecipeParserRejectsDuplicateInputCombos()
        {
            var text = "input,output,probability\n\"0 1\",2,100\n\"1 0\",3,50\n";
            Assert.Throws<ImportException>(() => new RecipeCsvParser().Parse(text));
        }

        [Test]
        public void RecipeParserRejectsEffectWithoutParameter()
        {
            var text = "input,output,probability\n0,null,100,sound\n";
            Assert.Throws<ImportException>(() => new RecipeCsvParser().Parse(text));
        }

        [Test]
        public void DatabaseRejectsUnknownCardAndEffectAndEnding()
        {
            const string endings = "id,text,background_key\nok_end,text,death_red\n";
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                Cards, "input,output,probability\n9,null,100\n", "", "0,1", endings));
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                Cards, "input,output,probability\n0,null,100,explode x\n", "", "0,1", endings));
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                Cards, "input,output,probability\n0,null,100,\"death missing_end\"\n", "", "0,1", endings));
        }

        [Test]
        public void DatabaseRejectsUnknownInitialCard()
        {
            const string endings = "id,text,background_key\nok_end,text,death_red\n";
            Assert.Throws<ImportException>(() => GameDatabase.Load(
                Cards, "input,output,probability\n", "", "99", endings));
        }

        [Test]
        public void FullDatabaseLoads()
        {
            const string fullCards = "id,name,image,description\n0,a,,\n1,b,,\n2,c,,\n3,d,,\n";
            const string recipes = "input,output,probability,effects\n\"0 1\",\"2 3\",100,\"sound shot.wav\"\n";
            const string hazards = "card_id,scope,threshold,probability,consume,output,effect_type,effect_param\n3,pile,1,10,1,,death,ok_end\n";
            const string endings = "id,text,background_key\nok_end,text,death_red\n";
            var db = GameDatabase.Load(fullCards, recipes, hazards, "0,1", endings);
            Assert.AreEqual(4, db.Cards.Count);
            Assert.AreEqual(1, db.Recipes.Count);
            Assert.AreEqual(1, db.Hazards.Count);
            Assert.AreEqual(HazardScope.Pile, db.Hazards[0].Scope);
            Assert.IsTrue(db.Hazards[0].ConsumeOne);
            CollectionAssert.AreEqual(new List<int> { 0, 1 }, db.InitialCards);
        }
    }
}
