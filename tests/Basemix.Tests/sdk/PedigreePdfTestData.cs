using Basemix.Lib.Rats;
using Bogus;

namespace Basemix.Tests.sdk;

public sealed record PedigreePdfTestData(
    string Name,
    string Variety,
    string RatteryName,
    string LitterName,
    string FooterText,
    DateOnly DateOfBirth)
{
    public string[] NameWords => this.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    public string[] VarietyWords => this.Variety.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    public string[] ExpectedWords => this.NameWords.Concat(this.VarietyWords).ToArray();
}

public static class PedigreePdfTestDataFactory
{
    public static PedigreePdfTestData Create(int seed)
    {
        var faker = SeededFaker(seed);
        var words = UniqueWords(faker, 6 + 8);
        var sex = faker.PickRandom(Sex.Buck, Sex.Doe);

        return new PedigreePdfTestData(
            Name: string.Join(" ", words.Take(6)),
            Variety: $"({sex}) {string.Join(" ", words.Skip(6))}",
            RatteryName: string.Join(" ", faker.Lorem.Words(2)),
            LitterName: faker.Lorem.Word(),
            FooterText: string.Join(" ", faker.Lorem.Words(2)),
            DateOfBirth: faker.Date.PastDateOnly(5));
    }

    public static string LongWord(int seed)
    {
        var faker = SeededFaker(seed);
        return string.Concat(Enumerable.Repeat(faker.Lorem.Word(), 30));
    }

    private static Faker SeededFaker(int seed) =>
        new() {Random = new Randomizer(seed)};

    private static List<string> UniqueWords(Faker faker, int count)
    {
        var words = new List<string>();
        while (words.Count < count)
        {
            var word = faker.Lorem.Word();
            if (!words.Contains(word))
            {
                words.Add(word);
            }
        }

        return words;
    }
}
