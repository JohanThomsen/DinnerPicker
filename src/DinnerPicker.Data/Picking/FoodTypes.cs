using System.Text.RegularExpressions;

namespace DinnerPicker.Data.Picking;

/// <summary>
/// The food types people can say yes or no to. The word lists come from the imported recipes. They are a help for
/// picking dinner, not an allergy check.
/// </summary>
public static partial class FoodTypes
{
    private static readonly FoodType Chicken = new("chicken", "Chicken",
        "kylling* *kylling *høne hønse*");

    private static readonly FoodType Beef = new("beef", "Beef",
        "okse* kalv kalve* *beef hakkebøf* bøf bøffer* tykstegsbøf entrecote* striploin angus *steak ribeye* onglet culottesteg",
        butNot: "hjortesteak");

    private static readonly FoodType Pork = new("pork", "Pork",
        "svin* *flæsk* *bacon* *skinke* *pølse* *pølser medister* pork chorizo* salami* pepperoni* prosciutto* pancetta* "
        + "guanciale* nduja salsiccia* mortadella* spareribs ribbensteg nakkefilet nakkekotelet* kotelet* kamsteg",
        butNot: "pølsebrød");

    private static readonly FoodType Lamb = new("lamb", "Lamb", "lam lamme*");

    private static readonly FoodType Fish = new("fish", "Fish",
        "fisk* *fisk laks* *laks torsk* tun tunfisk* *sej sejfilet* rødspætte* ørred* kuller* kulmule* helleflynder* "
        + "pangasius* havbars* dorade* sild* makrel* ansjos* barramundi stenbiderrogn",
        butNot: "laksa",
        traces: "fish fishsauce");

    private static readonly FoodType Shellfish = new("shellfish", "Shellfish",
        "reje rejer* *rejer *musling* *hummer hummerhale* krabbe*",
        butNot: "muslingeskaller",
        traces: "østers østersauce østerssauce");

    /// <summary>Meat that is no choice of its own, but keeps a recipe from being vegetarian.</summary>
    private static readonly FoodType OtherMeat = new("other-meat", "Other meat",
        "*kød kødboller* and juleand andebryst* andelår* andekød* andesteg* andefedt kalkun* gås gåsen gåse* hjorte* "
        + "*culotte *mørbrad indmad* kråsen kebab gulasch frikadelle*");

    private static readonly FoodType[] MeatAndFish = [Chicken, Beef, Pork, Lamb, Fish, Shellfish, OtherMeat];

    /// <summary>The one type that is about what is missing: no meat or fish, not even as stock.</summary>
    public static readonly FoodType Vegetarian = new("vegetarian", "Vegetarian", words: "");

    /// <summary>In the order to show them.</summary>
    public static IReadOnlyList<FoodType> All { get; } =
    [
        new("rice", "Rice", "ris *ris risotto*", butNot: "blomkålsris"),
        new("pasta", "Pasta",
            "pasta* spaghetti* tagliatelle* lasagne* penne fusilli rigatoni linguine orzo farfalle makaroni conchiglie "
            + "casarecce orecchiette girasoli *tortelloni tortellini ravioli tagliolini "
            + "pappardelle macaroni",
            butNot: "pastasauce"),
        new("potatoes", "Potatoes", "*kartof*", butNot: "kartoffelmel"),
        Chicken,
        Beef,
        Pork,
        Lamb,
        Fish,
        Shellfish,
        Vegetarian,
        new("cheese", "Cheese",
            "ost *ost oste* parmesan* parmigiano grana pecorino* mozzarella* feta* cheddar* halloumi* gouda* burrata "
            + "mascarpone ricotta* gruyère emmentaler gorgonzola* brie manchego paneer",
            butNot: "*frost *frokost *most boost",
            traces: "*pesto* mornaysauce"),
        new("eggs", "Eggs", "æg *æg ægge*", traces: "ægnudler æggenudler *mayonnaise *aioli remoulade* bearnaise*"),
        new("beans", "Beans and lentils",
            "bønne* *bønner linse* *linser kikært* edamame* *beans",
            butNot: "bønnespirer",
            traces: "hummus* falafel*"),
        new("mushrooms", "Mushrooms",
            "*svampe* *champignon* kantarel* shiitake* portobello* østershat* shimeji"),
        new("nuts", "Nuts",
            "nødder *nødder nødde* cashewnødde* mandel* mandler peanut* pistacie* pekan*",
            butNot: "kokosnødder",
            traces: "dukkah* satay*"),
    ];

    /// <summary>A keyword that says nothing: it is on dishes with only the one or the other.</summary>
    private const string FishOrShellfish = "Fisk & Skaldyr";

    private static readonly Dictionary<string, FoodType> ById = All.ToDictionary(type => type.Id);

    public static FoodType? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>The types a recipe matches: the food is an ingredient, not only a trace such as chicken stock.</summary>
    /// <param name="ingredients">The recipe's ingredient lines.</param>
    /// <param name="keywords">The recipe's keywords.</param>
    public static IReadOnlyList<FoodType> Matching(IEnumerable<string> ingredients, IEnumerable<string> keywords)
    {
        var words = FoodWords(ingredients, keywords);
        return [.. All.Where(type => IsIn(type, words))];
    }

    /// <summary>
    /// At least one included type is in the recipe, if there are any, and no excluded type is, not even as a trace.
    /// </summary>
    internal static bool Pass(
        IReadOnlyCollection<FoodType> included,
        IReadOnlyCollection<FoodType> excluded,
        IEnumerable<string> ingredients,
        IEnumerable<string> keywords)
    {
        if (included.Count == 0 && excluded.Count == 0)
        {
            return true;
        }

        var words = FoodWords(ingredients, keywords);
        return (included.Count == 0 || included.Any(type => IsIn(type, words)))
            && !excluded.Any(type => type == Vegetarian ? IsIn(type, words) : words.Any(type.IsHintedAtBy));
    }

    private static bool IsIn(FoodType type, List<string> words) => type == Vegetarian
        ? !MeatAndFish.Any(meat => words.Any(meat.IsHintedAtBy))
        : words.Any(type.IsMarkedBy);

    private static List<string> FoodWords(IEnumerable<string> ingredients, IEnumerable<string> keywords) =>
        [.. ingredients
            .Select(line => NotTheFood().Replace(line, ""))
            .Concat(keywords.Where(keyword => !keyword.Equals(FishOrShellfish, StringComparison.OrdinalIgnoreCase)))
            .SelectMany(text => Word().Matches(text).Select(word => word.Value))];

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    /// <summary>
    /// What a line is for ("¼ tsk Salt til fisk"), and what stands in for meat ("Vegansk kebab", "Plantefars").
    /// </summary>
    [GeneratedRegex(@"(?:\s+til|\b(?:plante|vegansk|vegetar)\w*)\b.*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NotTheFood();
}
