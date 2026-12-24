using DinnerPicker.Data.Picking;

namespace DinnerPicker.Tests;

public class FoodTypesTests
{
    /// <summary>Recipes of the real set, with the lines that say something about their food.</summary>
    [Theory]
    [InlineData("250 g Torsk; 150 g Jasminris; 30 g Fish sauce; 1 stk Mango; 3 dl Vand til ris; ¼ tsk Salt til fisk", "Thai", "rice fish")]
    [InlineData("½ spidskål, fintsnittet; 1 dl peanuts, grofthakkede; 1 spsk fishsauce", "Asiatisk;Salat;Vegetar", "nuts")]
    [InlineData("250 g kyllingebryst, skåret i tynde strimler (kan undlades, hvis vegetar); 1 dåse kikærter, drænede og skyllede; 100 g cheddar, groftrevet", "Suppe", "chicken cheese beans")]
    [InlineData("250 g Hakket oksekød; 4 g Kyllingebouillon; 20 g Finrevet ost; 1 pakke Pasta", "Italiensk", "pasta beef cheese")]
    [InlineData("300 g Lammeculotte; 10 g Kyllingefond; 400 g Små kartofler; 150 g Grønne bønner", "", "potatoes lamb beans")]
    [InlineData("4 æg; 4 skiver bacon, (undlad hvis vegetar); 350 g babykartofler, kogte og skåret i halve", "Salat", "potatoes pork eggs")]
    [InlineData("500 g pasta; 200 g champignon, i kvarte; 100 g chorizo, skåret i skiver", "Pasta", "pasta pork mushrooms")]
    [InlineData("250 g vannamei tigerrejer, optøede; 30 g cashewnødder, ristede", "", "shellfish nuts")]
    [InlineData("200 g Plantefars; ½ tsk Salt til kødboller; 1 stk Tomat", "", "vegetarian")]
    [InlineData("200 g Plantebaserede kyllingestykker; 150 g Basmatiris", "", "rice vegetarian")]
    public void Recipe_matches_its_food_types(string ingredients, string keywords, string expected)
    {
        var types = FoodTypes.Matching(ingredients.Split("; "), keywords.Split(';'));

        Assert.Equal(expected.Split(' '), types.Select(type => type.Id));
    }

    [Theory]
    [InlineData("salt og friskkværnet peber")] // not rice
    [InlineData("1 spsk riseddike")]
    [InlineData("150 g Blomkålsris")]
    [InlineData("20 g Ingefærpasta")] // a paste
    [InlineData("50 g GA-Laksa")] // not salmon
    [InlineData("4 stk Pølsebrød")]
    [InlineData("1 tsk Muskatnød")]
    [InlineData("150 g Østershatte", "mushrooms")] // not oysters
    [InlineData("1 dl æblemost")] // not cheese
    public void Words_inside_other_words_do_not_count(string ingredient, string expected = "")
    {
        var types = FoodTypes.Matching([ingredient], ["Frokost"]).Select(type => type.Id);

        Assert.Equal(expected, string.Join(' ', types.Except(["vegetarian"])));
    }

    [Theory]
    [InlineData("1 dl kyllingebouillon")]
    [InlineData("1 spsk fishsauce")]
    [InlineData("125 g Rumpsteak")]
    [InlineData("2 stk Andebryst")]
    [InlineData("1 kalkun")]
    public void Meat_and_fish_are_not_vegetarian_even_as_stock(string ingredient)
    {
        Assert.DoesNotContain(FoodTypes.Vegetarian, FoodTypes.Matching([ingredient, "500 g kartofler"], []));
    }

    [Fact]
    public void Keywords_count_too()
    {
        Assert.Contains(FoodTypes.Find("pasta"), FoodTypes.Matching(["1 citron"], ["Pasta"]));
    }

    [Fact]
    public void Keyword_for_fish_or_shellfish_does_not_make_mussels_fish()
    {
        var types = FoodTypes.Matching(["1 kg venusmuslinger"], ["Fisk & Skaldyr"]);

        Assert.Equal(["shellfish"], types.Select(type => type.Id));
    }

    [Fact]
    public void Ids_are_unique_and_unknown_ones_are_not_found()
    {
        Assert.Equal(15, FoodTypes.All.Select(type => type.Id).Distinct().Count());
        Assert.All(FoodTypes.All, type => Assert.Same(type, FoodTypes.Find(type.Id)));
        Assert.Null(FoodTypes.Find("other-meat"));
    }
}
