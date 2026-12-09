// Edited on Dec 8, 2026 @ 17:58:00 -> Add 348 unique pre-categorized Family Feud surveys from PlayFamilyFeud collection (1,099 total surveys)
using FamilyFeud.Models;

namespace FamilyFeud.Services;

public static class SurveySeedData
{
    public const string CategoryClassicTv = "Classic TV Show Favorites";
    public const string CategoryFunny = "Funny & Hilarious";
    public const string CategoryKids = "Kids & Family Friendly";
    public const string CategoryEveryday = "Everyday Life & Home";
    public const string CategoryFood = "Food, Drink & Dining";
    public const string CategoryPopCulture = "Pop Culture, TV & Music";
    public const string CategoryWork = "Work, Money & Tech";
    public const string CategoryTravel = "Travel, Holidays & Outdoors";
    public const string CategorySports = "Sports, Games & Bar Night";
    public const string CategoryRelationships = "Relationships & Dating";
    public const string CategoryAdultsOnly = "Adults Only (18+ / Cheeky)";
    public const string CategorySuddenDeath = "Sudden Death (Tie-Breaker)";

    private static FeudSurvey SD(string question, string topAnswer, int points, bool isAdult = false) =>
        new()
        {
            Category = CategorySuddenDeath,
            Question = question,
            IsAdultOnly = isAdult,
            IsSuddenDeath = true,
            IsBuiltIn = true,
            Answers = [new SurveyAnswer { Rank = 1, AnswerText = topAnswer, Points = points }]
        };

    private static FeudSurvey S(string category, string question, bool isAdult, params (string Text, int Pts)[] answers)
    {
        var survey = new FeudSurvey
        {
            Category = category,
            Question = question,
            IsAdultOnly = isAdult,
            IsBuiltIn = true
        };
        for (int i = 0; i < answers.Length; i++)
        {
            survey.Answers.Add(new SurveyAnswer
            {
                Rank = i + 1,
                AnswerText = answers[i].Text,
                Points = answers[i].Pts
            });
        }
        return survey;
    }

    public static List<FeudSurvey> BuildAllSurveys()
    {
        var list = new List<FeudSurvey>(1100);

        // =========================================================================
        // 1. EVERYDAY LIFE & HOME (40 surveys)
        // =========================================================================
        list.Add(S(CategoryEveryday, "Name something people lose inside their own house.", false,
            ("Keys", 36), ("Phone", 24), ("TV Remote", 18), ("Glasses", 10), ("Wallet / Purse", 7), ("Socks", 5)));
        list.Add(S(CategoryEveryday, "Name something you do right after waking up.", false,
            ("Check Phone", 30), ("Use Bathroom", 26), ("Brush Teeth", 18), ("Make Coffee", 14), ("Hit Snooze", 7), ("Stretch", 5)));
        list.Add(S(CategoryEveryday, "Name a chore people put off as long as possible.", false,
            ("Laundry / Folding", 28), ("Dishes", 24), ("Cleaning Bathroom", 20), ("Vacuuming", 12), ("Taking Out Trash", 9), ("Mowing Lawn", 7)));
        list.Add(S(CategoryEveryday, "Name something you always keep in your car.", false,
            ("Phone Charger", 28), ("Sunglasses", 22), ("Registration / Insurance", 18), ("Napkins / Tissues", 13), ("Umbrella", 10), ("Spare Change", 9)));
        list.Add(S(CategoryEveryday, "Name a reason someone might be late to an event.", false,
            ("Traffic", 38), ("Overslept", 24), ("Couldn't Find Keys", 14), ("Kids / Family", 11), ("Getting Ready", 8), ("Weather", 5)));
        list.Add(S(CategoryEveryday, "Name something people buy at the last minute.", false,
            ("Birthday / Holiday Gift", 34), ("Milk / Groceries", 24), ("Greeting Card", 16), ("Batteries", 11), ("Ice", 9), ("Flowers", 6)));
        list.Add(S(CategoryEveryday, "Name something you find in almost every junk drawer.", false,
            ("Batteries", 29), ("Pens / Pencils", 23), ("Rubber Bands", 16), ("Tape", 13), ("Scissors", 11), ("Old Keys", 8)));
        list.Add(S(CategoryEveryday, "Name a sound that wakes people up in the middle of the night.", false,
            ("Barking Dog", 28), ("Thunder / Storm", 22), ("Smoke Detector Beep", 18), ("Phone Notification", 14), ("Siren", 10), ("Creaking Floor", 8)));
        list.Add(S(CategoryEveryday, "Name something people forget to pack when moving.", false,
            ("Toilet Paper", 32), ("Phone Charger", 22), ("Box Cutter / Scissors", 16), ("Towels", 12), ("Soap", 10), ("Lightbulbs", 8)));
        list.Add(S(CategoryEveryday, "Name something you always check before leaving the house.", false,
            ("Phone", 32), ("Keys", 28), ("Wallet", 18), ("Stove / Appliances", 10), ("Door Locked", 7), ("Hair / Mirror", 5)));
        list.Add(S(CategoryEveryday, "Name a place where people fall asleep besides a bed.", false,
            ("Couch / Sofa", 42), ("Airplane / Car", 22), ("Recliner", 16), ("Desk / Work", 10), ("Movie Theater", 6), ("Beach", 4)));
        list.Add(S(CategoryEveryday, "Name something people complain about in their neighborhood.", false,
            ("Loud Neighbors / Music", 30), ("Parking", 24), ("Barking Dogs", 18), ("Trash / Messy Yards", 13), ("Traffic / Speeding", 10), ("HOA Rules", 5)));
        list.Add(S(CategoryEveryday, "Name something you might find under a couch cushion.", false,
            ("Loose Change", 35), ("TV Remote", 24), ("Food Crumbs", 16), ("Pens", 11), ("Hair Ties", 8), ("Socks", 6)));
        list.Add(S(CategoryEveryday, "Name a reason people call a plumber.", false,
            ("Clogged Toilet / Drain", 40), ("Leaky Pipe / Faucet", 28), ("No Hot Water", 16), ("Running Toilet", 9), ("Garbage Disposal", 7)));
        list.Add(S(CategoryEveryday, "Name something people do when the power goes out.", false,
            ("Light Candles / Flashlights", 36), ("Check Phone", 24), ("Go Outside / Check Neighbors", 15), ("Play Board Games", 11), ("Go to Sleep", 8), ("Eat Fridge Food", 6)));
        list.Add(S(CategoryEveryday, "Name something you see in almost every bathroom.", false,
            ("Toothbrush", 28), ("Toilet Paper", 25), ("Towels", 18), ("Soap", 13), ("Mirror", 9), ("Shampoo", 7)));
        list.Add(S(CategoryEveryday, "Name a pet people commonly own besides a dog or cat.", false,
            ("Fish", 36), ("Bird", 24), ("Hamster / Guinea Pig", 18), ("Rabbit", 10), ("Turtle", 7), ("Snake / Lizard", 5)));
        list.Add(S(CategoryEveryday, "Name something people do while waiting at the DMV.", false,
            ("Scroll on Phone", 44), ("Sigh / Complain", 20), ("Read a Book / Magazine", 14), ("People Watch", 12), ("Nap", 6), ("Listen to Music", 4)));
        list.Add(S(CategoryEveryday, "Name something people buy in bulk.", false,
            ("Toilet Paper", 34), ("Paper Towels", 22), ("Water Bottles", 16), ("Snacks / Chips", 12), ("Rice / Pasta", 9), ("Batteries", 7)));
        list.Add(S(CategoryEveryday, "Name something that gets harder to do as you get older.", false,
            ("Get Out of Bed / Stand Up", 32), ("Stay Up Late", 24), ("Remember Names", 16), ("Lose Weight", 13), ("Read Small Print", 9), ("Run / Exercise", 6)));
        list.Add(S(CategoryEveryday, "Name something you borrow from a neighbor.", false,
            ("Tools / Ladder", 34), ("Sugar / Eggs / Flour", 26), ("Lawnmower", 16), ("Jumper Cables", 11), ("Wi-Fi", 8), ("Trash Bin Space", 5)));
        list.Add(S(CategoryEveryday, "Name a smell that immediately reminds people of home.", false,
            ("Baking Cookies / Bread", 32), ("Fresh Coffee", 22), ("Clean Laundry", 18), ("Dinner Cooking", 14), ("Fireplace / Wood", 8), ("Cut Grass", 6)));
        list.Add(S(CategoryEveryday, "Name something people do in the shower besides washing.", false,
            ("Sing", 44), ("Daydream / Think", 24), ("Brush Teeth", 14), ("Shave", 12), ("Cry", 6)));
        list.Add(S(CategoryEveryday, "Name something you always see at a garage sale.", false,
            ("Old Clothes", 30), ("Books", 22), ("Toys / Games", 18), ("Kitchen Gadgets", 14), ("Furniture", 10), ("Exercise Equipment", 6)));
        list.Add(S(CategoryEveryday, "Name something people hate stepping on barefoot.", false,
            ("LEGO / Toys", 46), ("Water / Wet Spot", 20), ("Pet Mess", 14), ("Glass / Sharp Object", 12), ("Cold Tile", 8)));
        list.Add(S(CategoryEveryday, "Name a reason someone might change their locks.", false,
            ("Lost Keys", 34), ("Moved Into New Home", 28), ("Breakup / Ex-Partner", 20), ("Break-In / Theft", 12), ("Roommate Moved Out", 6)));
        list.Add(S(CategoryEveryday, "Name something people keep on their nightstand.", false,
            ("Phone / Charger", 34), ("Lamp", 24), ("Glass of Water", 18), ("Book", 11), ("Glasses", 8), ("Alarm Clock", 5)));
        list.Add(S(CategoryEveryday, "Name something people do to cool down on a hot day.", false,
            ("Turn On AC / Fan", 36), ("Go Swimming", 26), ("Drink Ice Water", 16), ("Eat Ice Cream", 12), ("Take Cold Shower", 10)));
        list.Add(S(CategoryEveryday, "Name something that always seems to break right after the warranty expires.", false,
            ("Phone / Electronics", 32), ("Car", 24), ("Washing Machine / Dryer", 18), ("TV", 14), ("Refrigerator", 12)));
        list.Add(S(CategoryEveryday, "Name something people do when they can't sleep.", false,
            ("Scroll on Phone", 38), ("Watch TV", 24), ("Read a Book", 14), ("Get a Snack / Water", 12), ("Count Sheep / Toss & Turn", 12)));
        list.Add(S(CategoryEveryday, "Name a reason people visit the hardware store.", false,
            ("Paint / Supplies", 26), ("Lightbulbs", 20), ("Tools", 18), ("Plumbing Parts", 15), ("Lawn / Garden", 12), ("Nails / Screws", 9)));
        list.Add(S(CategoryEveryday, "Name something people hang on their refrigerator.", false,
            ("Magnets", 30), ("Family Photos", 26), ("Kids' Artwork", 18), ("Grocery List", 12), ("Calendar / Schedule", 9), ("Takeout Menus", 5)));
        list.Add(S(CategoryEveryday, "Name something you see in a laundry room.", false,
            ("Washer & Dryer", 38), ("Detergent", 24), ("Laundry Basket", 16), ("Dryer Sheets", 12), ("Ironing Board", 10)));
        list.Add(S(CategoryEveryday, "Name a reason someone might repaint a room.", false,
            ("New Color / Style", 34), ("Moving In / Out", 24), ("Scuffs / Stains", 18), ("Nursery / Kids", 14), ("Boredom", 10)));
        list.Add(S(CategoryEveryday, "Name something people argue about regarding the thermostat.", false,
            ("Too Cold / Too Hot", 42), ("Who Touched It", 24), ("Electric Bill Cost", 20), ("Nighttime Temp", 14)));
        list.Add(S(CategoryEveryday, "Name something people always have too many of in their closet.", false,
            ("Shoes", 34), ("T-Shirts", 26), ("Hangers", 16), ("Jackets / Coats", 14), ("Jeans", 10)));
        list.Add(S(CategoryEveryday, "Name a household item people use to kill a bug.", false,
            ("Shoe / Slipper", 42), ("Flyswatter", 26), ("Paper Towel / Tissue", 16), ("Rolled-Up Magazine", 10), ("Vacuum", 6)));
        list.Add(S(CategoryEveryday, "Name something people do on a Sunday afternoon.", false,
            ("Watch Sports / TV", 32), ("Nap", 24), ("Meal Prep / Cook", 16), ("Laundry / Chores", 15), ("Visit Family", 13)));
        list.Add(S(CategoryEveryday, "Name something you always need more of at a family gathering.", false,
            ("Chairs / Seating", 36), ("Food", 26), ("Ice", 16), ("Parking", 12), ("Patience", 10)));
        list.Add(S(CategoryEveryday, "Name a reason someone might lock themselves out of the house.", false,
            ("Forgot Keys Inside", 42), ("Taking Out Trash", 22), ("Checking Mail", 16), ("Door Locked Automatically", 12), ("In a Rush", 8)));

        // =========================================================================
        // 2. FOOD, DRINK & DINING (40 surveys)
        // =========================================================================
        list.Add(S(CategoryFood, "Name a topping people put on pizza.", false,
            ("Pepperoni", 38), ("Extra Cheese", 22), ("Mushrooms", 14), ("Sausage", 12), ("Onions", 8), ("Pineapple", 6)));
        list.Add(S(CategoryFood, "Name something people put in their morning coffee.", false,
            ("Creamer / Milk", 40), ("Sugar", 30), ("Flavored Syrup", 12), ("Ice", 10), ("Whipped Cream", 8)));
        list.Add(S(CategoryFood, "Name a food people eat when they're sick.", false,
            ("Chicken Noodle Soup", 46), ("Crackers", 20), ("Toast", 14), ("Ice Cream / Popsicles", 10), ("Oatmeal", 10)));
        list.Add(S(CategoryFood, "Name a popular condiment people keep in the fridge.", false,
            ("Ketchup", 34), ("Mustard", 22), ("Mayonnaise", 20), ("Ranch Dressing", 14), ("Hot Sauce", 10)));
        list.Add(S(CategoryFood, "Name something you order at a drive-thru.", false,
            ("Burger", 34), ("French Fries", 28), ("Soda / Drink", 16), ("Chicken Nuggets", 12), ("Coffee", 10)));
        list.Add(S(CategoryFood, "Name a food that is messy to eat.", false,
            ("Ribs / Wings", 34), ("Spaghetti", 24), ("Tacos", 18), ("Sloppy Joes", 14), ("Watermelon", 10)));
        list.Add(S(CategoryFood, "Name a flavor of ice cream everyone loves.", false,
            ("Chocolate", 34), ("Vanilla", 28), ("Strawberry", 14), ("Cookies & Cream", 12), ("Mint Chocolate Chip", 12)));
        list.Add(S(CategoryFood, "Name something people grill at a backyard BBQ.", false,
            ("Burgers", 34), ("Hot Dogs", 24), ("Steak", 18), ("Chicken", 14), ("Corn on the Cob", 10)));
        list.Add(S(CategoryFood, "Name a snack people sneak into a movie theater.", false,
            ("Candy / Chocolate", 42), ("Chips", 22), ("Soda / Water", 16), ("Popcorn", 12), ("Fast Food", 8)));
        list.Add(S(CategoryFood, "Name a breakfast food you can eat any time of day.", false,
            ("Eggs", 32), ("Pancakes", 24), ("Bacon", 20), ("Waffles", 14), ("Cereal", 10)));
        list.Add(S(CategoryFood, "Name something people dip French fries into.", false,
            ("Ketchup", 46), ("Ranch", 20), ("Milkshake / Frosty", 14), ("Cheese Sauce", 12), ("Mayo", 8)));
        list.Add(S(CategoryFood, "Name a drink people order at a bar.", false,
            ("Beer", 36), ("Margarita", 20), ("Whiskey / Bourbon", 16), ("Vodka Soda / Cran", 14), ("Wine", 14)));
        list.Add(S(CategoryFood, "Name a food people pretend to like at fancy dinners.", false,
            ("Caviar", 30), ("Oysters", 24), ("Escargot", 20), ("Sushi", 14), ("Olives / Truffles", 12)));
        list.Add(S(CategoryFood, "Name something you always find in a Mexican restaurant.", false,
            ("Chips & Salsa", 40), ("Tacos", 24), ("Margaritas", 16), ("Guacamole", 12), ("Sombrero / Decor", 8)));
        list.Add(S(CategoryFood, "Name a fruit people put in a smoothie.", false,
            ("Strawberry", 34), ("Banana", 30), ("Blueberry", 16), ("Mango", 12), ("Pineapple", 8)));
        list.Add(S(CategoryFood, "Name something people eat right out of the jar.", false,
            ("Peanut Butter", 42), ("Pickles", 24), ("Nutella", 16), ("Olives", 10), ("Marshmallow Fluff", 8)));
        list.Add(S(CategoryFood, "Name a dessert people bring to a potluck.", false,
            ("Brownies", 30), ("Cookies", 26), ("Pie", 20), ("Cake / Cupcakes", 16), ("Banana Pudding", 8)));
        list.Add(S(CategoryFood, "Name a reason someone sends food back at a restaurant.", false,
            ("Cold Food", 34), ("Wrong Order", 28), ("Undercooked / Raw", 22), ("Hair in Food", 16)));
        list.Add(S(CategoryFood, "Name a cheese people put on a sandwich.", false,
            ("Cheddar", 34), ("American", 24), ("Swiss", 18), ("Provolone", 14), ("Mozzarella", 10)));
        list.Add(S(CategoryFood, "Name something people eat at midnight.", false,
            ("Pizza", 30), ("Cereal", 24), ("Ice Cream", 20), ("Chips", 14), ("Leftovers", 12)));
        list.Add(S(CategoryFood, "Name a vegetable kids refuse to eat.", false,
            ("Broccoli", 42), ("Brussels Sprouts", 24), ("Spinach", 14), ("Peas", 12), ("Lima Beans", 8)));
        list.Add(S(CategoryFood, "Name a popular soup.", false,
            ("Chicken Noodle", 36), ("Tomato", 24), ("Clam Chowder", 16), ("Broccoli Cheddar", 14), ("French Onion", 10)));
        list.Add(S(CategoryFood, "Name something people put on a baked potato.", false,
            ("Butter", 32), ("Sour Cream", 26), ("Cheese", 20), ("Bacon Bits", 14), ("Chives", 8)));
        list.Add(S(CategoryFood, "Name a food you eat with chopsticks.", false,
            ("Sushi", 36), ("Noodles / Ramen", 28), ("Rice", 20), ("Dumplings", 16)));
        list.Add(S(CategoryFood, "Name a drink you associate with summer.", false,
            ("Lemonade", 38), ("Iced Tea", 24), ("Margarita / Beer", 20), ("Smoothie", 10), ("Watermelon Juice", 8)));
        list.Add(S(CategoryFood, "Name something people spread on toast.", false,
            ("Butter", 38), ("Jelly / Jam", 26), ("Peanut Butter", 18), ("Avocado", 10), ("Cream Cheese", 8)));
        list.Add(S(CategoryFood, "Name a food that smells terrible when someone microwaves it at work.", false,
            ("Fish / Seafood", 54), ("Popcorn (Burnt)", 18), ("Broccoli", 12), ("Eggs", 10), ("Curry", 6)));
        list.Add(S(CategoryFood, "Name a popular type of cookie.", false,
            ("Chocolate Chip", 46), ("Oatmeal Raisin", 18), ("Sugar Cookie", 14), ("Peanut Butter", 12), ("Snickerdoodle", 10)));
        list.Add(S(CategoryFood, "Name something you find on a charcuterie board.", false,
            ("Cheese", 36), ("Crackers", 24), ("Salami / Meat", 20), ("Grapes", 12), ("Olives", 8)));
        list.Add(S(CategoryFood, "Name a fast food chain famous for chicken.", false,
            ("Chick-fil-A", 38), ("KFC", 26), ("Popeyes", 18), ("Raising Cane's", 12), ("Zaxby's", 6)));
        list.Add(S(CategoryFood, "Name a topping for nachos.", false,
            ("Cheese", 36), ("Jalapenos", 22), ("Sour Cream", 16), ("Salsa", 14), ("Ground Beef", 12)));
        list.Add(S(CategoryFood, "Name a food that comes in a can.", false,
            ("Soup", 32), ("Beans", 24), ("Tuna", 18), ("Corn / Veggies", 16), ("Spam", 10)));
        list.Add(S(CategoryFood, "Name something people drink to wake up besides coffee.", false,
            ("Energy Drink", 34), ("Tea", 26), ("Orange Juice", 20), ("Soda", 12), ("Ice Water", 8)));
        list.Add(S(CategoryFood, "Name a food people eat on Thanksgiving.", false,
            ("Turkey", 44), ("Mashed Potatoes", 22), ("Stuffing", 16), ("Pumpkin Pie", 10), ("Cranberry Sauce", 8)));
        list.Add(S(CategoryFood, "Name a salty snack.", false,
            ("Potato Chips", 36), ("Pretzels", 24), ("Popcorn", 18), ("Peanuts / Nuts", 14), ("Crackers", 8)));
        list.Add(S(CategoryFood, "Name something people put in a taco.", false,
            ("Ground Beef / Meat", 32), ("Cheese", 24), ("Lettuce", 16), ("Salsa", 14), ("Sour Cream", 14)));
        list.Add(S(CategoryFood, "Name a type of pie.", false,
            ("Apple", 36), ("Pumpkin", 24), ("Cherry", 16), ("Pecan", 14), ("Key Lime", 10)));
        list.Add(S(CategoryFood, "Name something you order at an Italian restaurant.", false,
            ("Spaghetti / Pasta", 34), ("Lasagna", 24), ("Pizza", 18), ("Chicken Parm", 14), ("Breadsticks", 10)));
        list.Add(S(CategoryFood, "Name a food that's better as leftovers.", false,
            ("Pizza", 38), ("Chili / Soup", 24), ("Lasagna", 18), ("Thanksgiving Dinner", 12), ("Chinese Food", 8)));
        list.Add(S(CategoryFood, "Name something people put on pancakes.", false,
            ("Maple Syrup", 46), ("Butter", 26), ("Whipped Cream", 12), ("Blueberries / Fruit", 10), ("Chocolate Chips", 6)));

        // =========================================================================
        // 3. POP CULTURE, TV & MUSIC (40 surveys)
        // =========================================================================
        list.Add(S(CategoryPopCulture, "Name a classic TV game show.", false,
            ("Wheel of Fortune", 30), ("Jeopardy!", 26), ("Family Feud", 22), ("The Price Is Right", 16), ("Who Wants to Be a Millionaire", 6)));
        list.Add(S(CategoryPopCulture, "Name a superhero everyone knows.", false,
            ("Spider-Man", 32), ("Batman", 28), ("Superman", 22), ("Iron Man", 10), ("Wonder Woman", 8)));
        list.Add(S(CategoryPopCulture, "Name a streaming service people subscribe to.", false,
            ("Netflix", 38), ("Disney+", 20), ("Amazon Prime", 18), ("Hulu", 14), ("Max / HBO", 10)));
        list.Add(S(CategoryPopCulture, "Name a song everyone sings at karaoke.", false,
            ("Don't Stop Believin'", 30), ("Sweet Caroline", 24), ("Bohemian Rhapsody", 18), ("Friends in Low Places", 16), ("I Will Survive", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous animated Disney movie.", false,
            ("The Lion King", 32), ("Frozen", 24), ("Beauty and the Beast", 16), ("Aladdin", 14), ("Toy Story", 14)));
        list.Add(S(CategoryPopCulture, "Name a musical instrument in a rock band.", false,
            ("Electric Guitar", 38), ("Drums", 30), ("Bass Guitar", 18), ("Keyboard / Piano", 14)));
        list.Add(S(CategoryPopCulture, "Name a famous sitcom from the 90s or 2000s.", false,
            ("Friends", 34), ("Seinfeld", 24), ("The Office", 20), ("Fresh Prince", 12), ("Frasier", 10)));
        list.Add(S(CategoryPopCulture, "Name a movie genre people watch on date night.", false,
            ("Rom-Com / Comedy", 38), ("Action", 24), ("Horror / Thriller", 20), ("Drama", 18)));
        list.Add(S(CategoryPopCulture, "Name a famous Elvis Presley song.", false,
            ("Hound Dog", 32), ("Jailhouse Rock", 26), ("Can't Help Falling in Love", 22), ("Blue Suede Shoes", 20)));
        list.Add(S(CategoryPopCulture, "Name a reality TV competition show.", false,
            ("American Idol", 28), ("Survivor", 24), ("The Voice", 20), ("Dancing with the Stars", 16), ("The Bachelor", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous movie franchise with at least 4 films.", false,
            ("Star Wars", 32), ("Fast & Furious", 24), ("James Bond", 18), ("Harry Potter", 16), ("Toy Story", 10)));
        list.Add(S(CategoryPopCulture, "Name a social media app people check every day.", false,
            ("Instagram", 30), ("TikTok", 28), ("Facebook", 22), ("YouTube", 12), ("X / Twitter", 8)));
        list.Add(S(CategoryPopCulture, "Name a famous country music star.", false,
            ("Dolly Parton", 30), ("Garth Brooks", 24), ("Johnny Cash", 18), ("Luke Bryan", 14), ("Carrie Underwood", 14)));
        list.Add(S(CategoryPopCulture, "Name a movie that makes people cry.", false,
            ("Titanic", 34), ("The Notebook", 26), ("Marley & Me", 18), ("Up", 12), ("Bambi", 10)));
        list.Add(S(CategoryPopCulture, "Name a classic 80s rock band.", false,
            ("Journey", 28), ("Bon Jovi", 24), ("Queen", 20), ("AC/DC", 16), ("Def Leppard", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous late-night talk show host.", false,
            ("Jimmy Fallon", 30), ("Johnny Carson", 24), ("David Letterman", 18), ("Jimmy Kimmel", 16), ("Stephen Colbert", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous video game character.", false,
            ("Mario", 42), ("Pac-Man", 20), ("Sonic", 16), ("Pikachu", 12), ("Master Chief", 10)));
        list.Add(S(CategoryPopCulture, "Name something people do during TV commercials.", false,
            ("Check Phone", 34), ("Use Bathroom", 26), ("Get a Snack", 22), ("Mute / Change Channel", 18)));
        list.Add(S(CategoryPopCulture, "Name a famous Christmas movie.", false,
            ("Elf", 30), ("Home Alone", 28), ("It's a Wonderful Life", 16), ("A Christmas Story", 14), ("Die Hard", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous horror movie villain.", false,
            ("Michael Myers", 28), ("Freddy Krueger", 26), ("Jason Voorhees", 22), ("Ghostface", 14), ("Chucky", 10)));
        list.Add(S(CategoryPopCulture, "Name a song you hear at every wedding.", false,
            ("Cha-Cha Slide", 28), ("Electric Slide", 24), ("YMCA", 20), ("Uptown Funk", 16), ("September", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous fictional detective.", false,
            ("Sherlock Holmes", 44), ("Scooby-Doo", 20), ("Batman", 16), ("Columbo", 12), ("Nancy Drew", 8)));
        list.Add(S(CategoryPopCulture, "Name a popular podcast topic.", false,
            ("True Crime", 38), ("Comedy", 24), ("Sports", 18), ("News / Politics", 12), ("History", 8)));
        list.Add(S(CategoryPopCulture, "Name a famous Beatles song.", false,
            ("Hey Jude", 32), ("Let It Be", 24), ("Yesterday", 20), ("Yellow Submarine", 14), ("Here Comes the Sun", 10)));
        list.Add(S(CategoryPopCulture, "Name a type of award show.", false,
            ("Oscars / Academy Awards", 36), ("Grammys", 28), ("Emmys", 20), ("Golden Globes", 16)));
        list.Add(S(CategoryPopCulture, "Name a famous cartoon cat or dog.", false,
            ("Scooby-Doo", 32), ("Garfield", 24), ("Tom (Tom & Jerry)", 18), ("Snoopy", 16), ("Clifford", 10)));
        list.Add(S(CategoryPopCulture, "Name a reason people stop watching a TV series.", false,
            ("Gets Boring / Bad Writing", 36), ("Favorite Character Dies", 24), ("Too Many Seasons", 18), ("Spoilers", 12), ("Canceled", 10)));
        list.Add(S(CategoryPopCulture, "Name a famous Michael Jackson song.", false,
            ("Thriller", 36), ("Billie Jean", 28), ("Beat It", 20), ("Smooth Criminal", 16)));
        list.Add(S(CategoryPopCulture, "Name a movie set in space.", false,
            ("Star Wars", 40), ("Star Trek", 22), ("Apollo 13", 16), ("Interstellar", 12), ("Gravity", 10)));
        list.Add(S(CategoryPopCulture, "Name something you see at a rock concert.", false,
            ("Stage Lights / Lasers", 28), ("Crowd Surfing / Hands Up", 24), ("Merch Table", 18), ("Beer / Drinks", 16), ("Phones Recording", 14)));
        list.Add(S(CategoryPopCulture, "Name a famous Muppet or Sesame Street character.", false,
            ("Kermit the Frog", 34), ("Elmo", 26), ("Big Bird", 18), ("Cookie Monster", 12), ("Miss Piggy", 10)));
        list.Add(S(CategoryPopCulture, "Name a popular music genre.", false,
            ("Rock", 28), ("Pop", 24), ("Country", 22), ("Hip-Hop / Rap", 16), ("R&B", 10)));
        list.Add(S(CategoryPopCulture, "Name a famous TV doctor show.", false,
            ("Grey's Anatomy", 38), ("ER", 24), ("House", 20), ("Scrubs", 10), ("The Good Doctor", 8)));
        list.Add(S(CategoryPopCulture, "Name a movie with a talking animal.", false,
            ("The Lion King", 30), ("Shrek (Donkey)", 26), ("Finding Nemo", 18), ("Babe", 14), ("Stuart Little", 12)));
        list.Add(S(CategoryPopCulture, "Name a famous Taylor Swift song.", false,
            ("Shake It Off", 34), ("Love Story", 24), ("Blank Space", 20), ("Cruel Summer", 12), ("Anti-Hero", 10)));
        list.Add(S(CategoryPopCulture, "Name something people collect related to pop culture.", false,
            ("Vinyl Records", 28), ("Action Figures / Funko", 26), ("Comic Books", 20), ("Trading Cards", 16), ("Movie Posters", 10)));
        list.Add(S(CategoryPopCulture, "Name a famous James Bond actor.", false,
            ("Sean Connery", 36), ("Daniel Craig", 28), ("Pierce Brosnan", 20), ("Roger Moore", 16)));
        list.Add(S(CategoryPopCulture, "Name a classic board game turned into a movie or show.", false,
            ("Clue", 38), ("Battleship", 24), ("Dungeons & Dragons", 20), ("Ouija", 18)));
        list.Add(S(CategoryPopCulture, "Name a TV show people binge-watch in one weekend.", false,
            ("Stranger Things", 30), ("The Office", 24), ("Breaking Bad", 20), ("Game of Thrones", 16), ("Friends", 10)));
        list.Add(S(CategoryPopCulture, "Name a famous Queen song.", false,
            ("Bohemian Rhapsody", 42), ("We Will Rock You", 24), ("We Are the Champions", 18), ("Don't Stop Me Now", 16)));

        // =========================================================================
        // 4. WORK, MONEY & TECH (38 surveys)
        // =========================================================================
        list.Add(S(CategoryWork, "Name an excuse people use to call in sick to work.", false,
            ("Stomach Bug / Food Poisoning", 34), ("Fever / Flu", 26), ("Migraine", 18), ("Family Emergency", 12), ("Car Trouble", 10)));
        list.Add(S(CategoryWork, "Name something people do during a boring Zoom meeting.", false,
            ("Check Phone / Text", 34), ("Turn Camera Off", 24), ("Work on Something Else", 18), ("Eat / Snack", 14), ("Mute & Talk", 10)));
        list.Add(S(CategoryWork, "Name the first thing people would buy if they won the lottery.", false,
            ("House", 38), ("Car", 24), ("Pay Off Debt", 18), ("Vacation / Travel", 12), ("Invest / Save", 8)));
        list.Add(S(CategoryWork, "Name something people hate about their commute.", false,
            ("Traffic", 44), ("Bad Drivers", 22), ("Gas Prices", 16), ("Road Construction", 12), ("Waking Up Early", 6)));
        list.Add(S(CategoryWork, "Name a password mistake people make.", false,
            ("Using '123456' or 'password'", 34), ("Using Their Name / Birthday", 26), ("Same Password Everywhere", 22), ("Forgetting It", 18)));
        list.Add(S(CategoryWork, "Name something you see on almost every office desk.", false,
            ("Computer / Monitor", 34), ("Coffee Mug", 24), ("Pens / Notepad", 18), ("Phone", 14), ("Family Photo", 10)));
        list.Add(S(CategoryWork, "Name a job where you have to wear a uniform.", false,
            ("Police Officer", 30), ("Nurse / Doctor", 24), ("Firefighter", 18), ("Fast Food / Server", 16), ("Delivery Driver", 12)));
        list.Add(S(CategoryWork, "Name something people spend way too much money on.", false,
            ("Eating Out / Coffee", 34), ("Clothes / Shoes", 22), ("Phones / Tech", 18), ("Streaming / Subscriptions", 14), ("Cars", 12)));
        list.Add(S(CategoryWork, "Name a reason someone gets fired from a job.", false,
            ("Always Late / No-Show", 34), ("Stealing", 24), ("Bad Attitude", 18), ("Poor Performance", 14), ("Social Media Post", 10)));
        list.Add(S(CategoryWork, "Name something people do on payday.", false,
            ("Pay Bills", 38), ("Go Out to Eat", 24), ("Shop", 18), ("Check Bank Account", 12), ("Save / Transfer", 8)));
        list.Add(S(CategoryWork, "Name a tech item people replace every few years.", false,
            ("Smartphone", 46), ("Laptop / Computer", 24), ("Headphones / Earbuds", 14), ("TV", 10), ("Smartwatch", 6)));
        list.Add(S(CategoryWork, "Name something people say in a job interview.", false,
            ("'I'm a hard worker'", 34), ("'I'm a team player'", 26), ("'I'm a perfectionist'", 18), ("'I love a challenge'", 12), ("'Thank you for your time'", 10)));
        list.Add(S(CategoryWork, "Name a subscription people forget to cancel.", false,
            ("Gym Membership", 36), ("Streaming Service", 28), ("Music App", 16), ("Magazine / App Trial", 12), ("Cloud Storage", 8)));
        list.Add(S(CategoryWork, "Name something people lose at the office.", false,
            ("Pens", 38), ("Stapler", 22), ("Lunch (Stolen from Fridge)", 18), ("ID Badge", 12), ("Scissors", 10)));
        list.Add(S(CategoryWork, "Name a way people try to save money.", false,
            ("Cook at Home", 34), ("Use Coupons / Sales", 24), ("Cancel Subscriptions", 16), ("Make Coffee at Home", 14), ("Budgeting", 12)));
        list.Add(S(CategoryWork, "Name a perk employees love at work.", false,
            ("Free Food / Coffee", 32), ("Work From Home", 28), ("Paid Time Off", 20), ("Bonuses", 12), ("Casual Dress Code", 8)));
        list.Add(S(CategoryWork, "Name something that causes a computer to run slowly.", false,
            ("Too Many Tabs Open", 34), ("Viruses / Malware", 26), ("Needs Update / Restart", 20), ("Full Hard Drive", 12), ("Old Hardware", 8)));
        list.Add(S(CategoryWork, "Name a place where you have to tip.", false,
            ("Restaurant", 42), ("Bar / Bartender", 24), ("Hair Salon / Barber", 16), ("Delivery Driver", 12), ("Valet", 6)));
        list.Add(S(CategoryWork, "Name something people do right before retiring.", false,
            ("Plan a Vacation", 34), ("Count Down the Days", 26), ("Meet Financial Advisor", 18), ("Train Replacement", 12), ("Clean Out Desk", 10)));
        list.Add(S(CategoryWork, "Name a reason a phone battery dies so fast.", false,
            ("Too Much Screen Time", 36), ("Apps Running in Background", 24), ("Old Battery", 20), ("High Brightness", 12), ("Weak Signal", 8)));
        list.Add(S(CategoryWork, "Name something people buy online instead of in a store.", false,
            ("Clothes / Shoes", 32), ("Electronics", 24), ("Books", 18), ("Household Supplies", 14), ("Gifts", 12)));
        list.Add(S(CategoryWork, "Name a job that requires working nights.", false,
            ("Nurse / Hospital Staff", 32), ("Bartender / Server", 24), ("Police Officer", 18), ("Security Guard", 14), ("DJ / Musician", 12)));
        list.Add(S(CategoryWork, "Name something people complain about with Wi-Fi.", false,
            ("Too Slow / Buffering", 44), ("Keeps Disconnecting", 28), ("Password Too Long", 16), ("Dead Zones", 12)));
        list.Add(S(CategoryWork, "Name a bill people hate paying every month.", false,
            ("Rent / Mortgage", 34), ("Electric / Utilities", 24), ("Car Insurance", 18), ("Phone / Internet", 14), ("Credit Card", 10)));
        list.Add(S(CategoryWork, "Name something you see in a break room.", false,
            ("Microwave", 32), ("Refrigerator", 26), ("Coffee Maker", 22), ("Table & Chairs", 12), ("Vending Machine", 8)));
        list.Add(S(CategoryWork, "Name a reason someone checks their email.", false,
            ("Work", 36), ("Order / Shipping Updates", 24), ("Bills / Banking", 18), ("Coupons / Deals", 12), ("Newsletters", 10)));
        list.Add(S(CategoryWork, "Name a skill people exaggerate on their resume.", false,
            ("Microsoft Excel", 36), ("Foreign Language", 24), ("Leadership", 18), ("Time Management", 12), ("Typing Speed", 10)));
        list.Add(S(CategoryWork, "Name something people do with spare change.", false,
            ("Put It in a Jar", 42), ("Leave It in Car", 24), ("Tip Jar", 16), ("Coinstar / Bank", 10), ("Give to Kids", 8)));
        list.Add(S(CategoryWork, "Name a reason someone might need a loan.", false,
            ("Buy a House", 38), ("Buy a Car", 28), ("College / Tuition", 16), ("Start a Business", 10), ("Medical Bills", 8)));
        list.Add(S(CategoryWork, "Name a feature people look for in a new phone.", false,
            ("Good Camera", 36), ("Battery Life", 28), ("Storage Space", 18), ("Screen Size", 10), ("Price", 8)));
        list.Add(S(CategoryWork, "Name something people do on their lunch break.", false,
            ("Eat", 40), ("Scroll on Phone", 24), ("Run Errands", 16), ("Go for a Walk", 12), ("Nap in Car", 8)));
        list.Add(S(CategoryWork, "Name a type of scam people get texted or called about.", false,
            ("Car Warranty", 32), ("Fake Bank / IRS", 26), ("Package Delivery", 20), ("Prize / Lottery", 12), ("Tech Support", 10)));
        list.Add(S(CategoryWork, "Name something that's always broken at a fast food place.", false,
            ("Ice Cream Machine", 58), ("Soda Fountain", 16), ("Card Reader", 14), ("Drive-Thru Speaker", 12)));
        list.Add(S(CategoryWork, "Name a reason people stay at a job they don't love.", false,
            ("Good Pay", 38), ("Benefits / Insurance", 26), ("Coworkers", 16), ("Flexibility", 12), ("Fear of Change", 8)));
        list.Add(S(CategoryWork, "Name something people keep in their wallet.", false,
            ("Driver's License / ID", 34), ("Debit / Credit Cards", 30), ("Cash", 18), ("Photos", 10), ("Receipts", 8)));
        list.Add(S(CategoryWork, "Name a popular side hustle.", false,
            ("Uber / DoorDash", 38), ("Selling Online (eBay/Etsy)", 24), ("Freelancing", 16), ("Dog Walking / Sitting", 12), ("Tutoring", 10)));
        list.Add(S(CategoryWork, "Name something you hear on a conference call.", false,
            ("'You're on mute!'", 44), ("'Can you see my screen?'", 24), ("Dog Barking", 16), ("Echoing Audio", 10), ("'Sorry, go ahead'", 6)));
        list.Add(S(CategoryWork, "Name a reason someone asks for a raise.", false,
            ("More Responsibilities", 34), ("Cost of Living / Inflation", 26), ("Great Performance", 20), ("Years at Company", 12), ("Another Job Offer", 8)));

        // =========================================================================
        // 5. TRAVEL, HOLIDAYS & OUTDOORS (38 surveys)
        // =========================================================================
        list.Add(S(CategoryTravel, "Name something people always forget to pack for a trip.", false,
            ("Toothbrush", 32), ("Phone Charger", 28), ("Underwear / Socks", 16), ("Sunscreen", 12), ("Deodorant", 12)));
        list.Add(S(CategoryTravel, "Name something you see at the beach.", false,
            ("Sand", 28), ("Ocean / Waves", 24), ("Umbrellas / Chairs", 18), ("Seagulls", 16), ("Sunscreen / Towels", 14)));
        list.Add(S(CategoryTravel, "Name a popular US vacation destination.", false,
            ("Disney World / Orlando", 30), ("Las Vegas", 24), ("Hawaii", 20), ("New York City", 14), ("Miami / Beach", 12)));
        list.Add(S(CategoryTravel, "Name something annoying that happens on an airplane.", false,
            ("Crying Baby", 34), ("Person Kicking Seat", 24), ("Middle Seat / No Legroom", 18), ("Turbulence", 14), ("Delayed Flight", 10)));
        list.Add(S(CategoryTravel, "Name something people bring on a camping trip.", false,
            ("Tent", 34), ("Sleeping Bag", 24), ("Flashlight", 16), ("Bug Spray", 14), ("Marshmallows / S'mores", 12)));
        list.Add(S(CategoryTravel, "Name a holiday where people eat too much.", false,
            ("Thanksgiving", 52), ("Christmas", 28), ("Easter", 10), ("4th of July", 10)));
        list.Add(S(CategoryTravel, "Name something you do at an airport while waiting to board.", false,
            ("Scroll on Phone", 34), ("Eat / Get Coffee", 26), ("People Watch", 16), ("Read", 14), ("Shop", 10)));
        list.Add(S(CategoryTravel, "Name a souvenir people buy on vacation.", false,
            ("T-Shirt / Hoodie", 34), ("Magnet", 24), ("Postcard", 16), ("Keychain", 14), ("Shot Glass / Mug", 12)));
        list.Add(S(CategoryTravel, "Name something people decorate for Christmas.", false,
            ("Christmas Tree", 46), ("Front Yard / House", 24), ("Fireplace Mantel", 16), ("Front Door (Wreath)", 14)));
        list.Add(S(CategoryTravel, "Name a popular Halloween costume.", false,
            ("Witch", 28), ("Ghost", 22), ("Vampire", 18), ("Superhero", 16), ("Zombie", 16)));
        list.Add(S(CategoryTravel, "Name something you see on a road trip.", false,
            ("Billboards", 28), ("Rest Stops / Gas Stations", 24), ("Semi Trucks", 20), ("Cows / Farms", 16), ("Fast Food Signs", 12)));
        list.Add(S(CategoryTravel, "Name something people do on New Year's Eve.", false,
            ("Watch Ball Drop", 34), ("Drink Champagne", 26), ("Go to a Party", 18), ("Kiss at Midnight", 12), ("Go to Sleep Early", 10)));
        list.Add(S(CategoryTravel, "Name a reason a flight gets delayed.", false,
            ("Bad Weather", 44), ("Mechanical Issue", 28), ("Late Crew / Plane", 16), ("Air Traffic", 12)));
        list.Add(S(CategoryTravel, "Name something people steal from a hotel room.", false,
            ("Shampoo / Soap", 42), ("Towels", 24), ("Pens / Notepads", 16), ("Coffee / Tea Packets", 10), ("Slippers / Robe", 8)));
        list.Add(S(CategoryTravel, "Name a wild animal you might see while hiking.", false,
            ("Deer", 34), ("Bear", 24), ("Snake", 18), ("Squirrel", 14), ("Coyote / Fox", 10)));
        list.Add(S(CategoryTravel, "Name something people do on Valentine's Day.", false,
            ("Go Out to Dinner", 36), ("Buy Flowers / Roses", 26), ("Give Chocolate", 18), ("Give a Card", 12), ("Watch a Movie", 8)));
        list.Add(S(CategoryTravel, "Name a country people dream of visiting.", false,
            ("Italy", 30), ("France", 24), ("Japan", 18), ("Australia", 14), ("Greece", 14)));
        list.Add(S(CategoryTravel, "Name something you need for a day at the lake.", false,
            ("Sunscreen", 30), ("Towels", 22), ("Cooler / Drinks", 20), ("Swimsuit", 16), ("Life Jacket / Float", 12)));
        list.Add(S(CategoryTravel, "Name a classic road trip game.", false,
            ("I Spy", 36), ("License Plate Game", 26), ("20 Questions", 18), ("Punch Buggy", 12), ("Alphabet Game", 8)));
        list.Add(S(CategoryTravel, "Name something people complain about at a hotel.", false,
            ("Noisy Neighbors / Hallway", 30), ("Uncomfortable Bed", 24), ("Dirty Room", 20), ("Bad Wi-Fi", 14), ("Thin Walls", 12)));
        list.Add(S(CategoryTravel, "Name a popular 4th of July activity.", false,
            ("Watch Fireworks", 44), ("Backyard BBQ", 28), ("Go to Pool / Beach", 16), ("Parade", 12)));
        list.Add(S(CategoryTravel, "Name something you see in a national park.", false,
            ("Mountains / Trees", 32), ("Wildlife", 24), ("Hiking Trails", 20), ("Waterfalls", 14), ("Tourists Taking Photos", 10)));
        list.Add(S(CategoryTravel, "Name a mode of transportation besides a car or plane.", false,
            ("Train", 34), ("Bus", 26), ("Boat / Cruise Ship", 20), ("Motorcycle", 12), ("Bicycle", 8)));
        list.Add(S(CategoryTravel, "Name something people buy at an airport.", false,
            ("Snacks / Water", 36), ("Coffee", 24), ("Magazine / Book", 16), ("Neck Pillow", 14), ("Souvenir", 10)));
        list.Add(S(CategoryTravel, "Name a flower people give on Mother's Day.", false,
            ("Roses", 36), ("Carnations", 24), ("Lilies", 16), ("Tulips", 14), ("Daisies", 10)));
        list.Add(S(CategoryTravel, "Name something people do in the snow.", false,
            ("Build a Snowman", 34), ("Sledding", 24), ("Snowball Fight", 20), ("Ski / Snowboard", 14), ("Shovel", 8)));
        list.Add(S(CategoryTravel, "Name a reason people go on a cruise.", false,
            ("All-Inclusive Food", 32), ("Visit Multiple Islands", 26), ("Relax / Ocean Views", 20), ("Entertainment / Shows", 12), ("No Driving", 10)));
        list.Add(S(CategoryTravel, "Name something you see at a theme park.", false,
            ("Roller Coasters", 40), ("Long Lines", 24), ("Overpriced Food", 16), ("Mascots / Characters", 12), ("Souvenir Shops", 8)));
        list.Add(S(CategoryTravel, "Name a popular St. Patrick's Day tradition.", false,
            ("Wear Green", 44), ("Drink Green Beer / Guinness", 26), ("Go to a Parade", 16), ("Eat Corned Beef", 14)));
        list.Add(S(CategoryTravel, "Name something you check before booking a hotel.", false,
            ("Price", 34), ("Reviews / Rating", 28), ("Location", 18), ("Free Breakfast / Wi-Fi", 12), ("Pool", 8)));
        list.Add(S(CategoryTravel, "Name a type of weather that ruins outdoor plans.", false,
            ("Rain / Thunderstorm", 48), ("Extreme Heat", 20), ("High Wind", 16), ("Snow / Ice", 16)));
        list.Add(S(CategoryTravel, "Name something people do when they get sunburned.", false,
            ("Put On Aloe Vera", 48), ("Take Cool Shower", 20), ("Stay Indoors", 16), ("Complain", 16)));
        list.Add(S(CategoryTravel, "Name a famous US landmark.", false,
            ("Statue of Liberty", 34), ("Grand Canyon", 24), ("Golden Gate Bridge", 18), ("Mount Rushmore", 14), ("White House", 10)));
        list.Add(S(CategoryTravel, "Name something people do on a rainy day.", false,
            ("Watch Movies / TV", 42), ("Nap", 22), ("Read a Book", 16), ("Play Board Games", 12), ("Clean / Organize", 8)));
        list.Add(S(CategoryTravel, "Name a popular spring break destination.", false,
            ("Cancun", 32), ("Miami / Florida", 28), ("Daytona / Panama City", 18), ("Cabo", 12), ("Bahamas", 10)));
        list.Add(S(CategoryTravel, "Name something people lose at the beach.", false,
            ("Sunglasses", 36), ("Flip-Flops", 24), ("Keys", 16), ("Jewelry / Ring", 14), ("Phone", 10)));
        list.Add(S(CategoryTravel, "Name a gift people give on Father's Day.", false,
            ("Necktie", 30), ("Tools", 26), ("Grill Gear", 18), ("Gift Card", 14), ("Golf Balls / Gear", 12)));
        list.Add(S(CategoryTravel, "Name something you see in a tourist's hands.", false,
            ("Camera / Phone", 44), ("Map / Brochure", 22), ("Iced Drink / Water", 16), ("Souvenir Bag", 10), ("Selfie Stick", 8)));

        // =========================================================================
        // 6. SPORTS, GAMES & BAR NIGHT (38 surveys)
        // =========================================================================
        list.Add(S(CategorySports, "Name a game people play at a bar or pub.", false,
            ("Pool / Billiards", 34), ("Darts", 28), ("Trivia", 16), ("Cornhole", 12), ("Poker / Cards", 10)));
        list.Add(S(CategorySports, "Name a sport that uses a round ball.", false,
            ("Basketball", 30), ("Soccer", 26), ("Baseball", 20), ("Golf", 14), ("Tennis", 10)));
        list.Add(S(CategorySports, "Name something fans yell at a referee.", false,
            ("'Are you blind?!'", 34), ("'Boo!'", 24), ("'Bad call!'", 18), ("'Open your eyes!'", 14), ("'Foul!'", 10)));
        list.Add(S(CategorySports, "Name a classic board game.", false,
            ("Monopoly", 36), ("Scrabble", 20), ("Clue", 16), ("Chess / Checkers", 16), ("Risk / Life", 12)));
        list.Add(S(CategorySports, "Name something people eat while watching the Super Bowl.", false,
            ("Chicken Wings", 34), ("Pizza", 26), ("Chips & Dip", 20), ("Nachos", 12), ("Chili", 8)));
        list.Add(S(CategorySports, "Name a sport played in the Winter Olympics.", false,
            ("Figure Skating", 30), ("Skiing", 26), ("Ice Hockey", 22), ("Snowboarding", 12), ("Bobsledding", 10)));
        list.Add(S(CategorySports, "Name something you see in a bowling alley.", false,
            ("Bowling Balls", 30), ("Bowling Shoes", 24), ("Pins", 20), ("Arcade Games", 14), ("Nachos / Beer", 12)));
        list.Add(S(CategorySports, "Name a card game people play for money.", false,
            ("Poker / Texas Hold'em", 48), ("Blackjack", 28), ("Baccarat", 10), ("Gin Rummy", 8), ("Spades", 6)));
        list.Add(S(CategorySports, "Name something a football player wears.", false,
            ("Helmet", 36), ("Shoulder Pads", 26), ("Jersey", 18), ("Cleats", 12), ("Mouthguard", 8)));
        list.Add(S(CategorySports, "Name a reason a baseball game gets delayed.", false,
            ("Rain", 54), ("Injury", 18), ("Fan on the Field", 14), ("Lights / Power Out", 8), ("Bees / Animal on Field", 6)));
        list.Add(S(CategorySports, "Name something people do at a tailgate party.", false,
            ("Grill / Eat", 34), ("Drink Beer", 30), ("Play Cornhole", 18), ("Listen to Music", 10), ("Throw a Football", 8)));
        list.Add(S(CategorySports, "Name a famous NBA player past or present.", false,
            ("Michael Jordan", 38), ("LeBron James", 30), ("Kobe Bryant", 16), ("Steph Curry", 10), ("Shaq", 6)));
        list.Add(S(CategorySports, "Name a prize you win at a carnival.", false,
            ("Stuffed Animal", 48), ("Goldfish", 22), ("Keychain", 12), ("Poster", 10), ("Inflatable Toy", 8)));
        list.Add(S(CategorySports, "Name something you hear at a karaoke bar.", false,
            ("Off-Key Singing", 34), ("Applause / Cheering", 24), ("80s Rock / Country", 18), ("DJ Calling Next Singer", 14), ("Laughter", 10)));
        list.Add(S(CategorySports, "Name a sport where you score a 'hat trick'.", false,
            ("Hockey", 54), ("Soccer", 34), ("Cricket / Darts", 12)));
        list.Add(S(CategorySports, "Name something golfers complain about.", false,
            ("Wind / Weather", 28), ("Slow Group Ahead", 26), ("Sand Traps / Water", 20), ("Putting / Green Speed", 16), ("Lost Balls", 10)));
        list.Add(S(CategorySports, "Name a reason people go to a sports bar.", false,
            ("Watch the Big Game", 40), ("Drink Beer", 24), ("Eat Wings / Burgers", 18), ("Hang Out with Friends", 18)));
        list.Add(S(CategorySports, "Name a classic arcade game.", false,
            ("Pac-Man", 38), ("Galaga", 20), ("Donkey Kong", 18), ("Street Fighter", 14), ("Pinball", 10)));
        list.Add(S(CategorySports, "Name something people bet on.", false,
            ("Football / Sports", 38), ("Horse Racing", 22), ("Poker / Casino", 18), ("Golf", 12), ("Boxing / UFC", 10)));
        list.Add(S(CategorySports, "Name a sport with a halftime.", false,
            ("Football", 44), ("Basketball", 32), ("Soccer", 24)));
        list.Add(S(CategorySports, "Name something a bartender always has behind the bar.", false,
            ("Liquor Bottles", 30), ("Ice", 22), ("Shaker / Strainer", 18), ("Glassware", 16), ("Limes / Lemons", 14)));
        list.Add(S(CategorySports, "Name a word that starts with 'Ball'.", false,
            ("Balloon", 30), ("Ballpark", 24), ("Ballerina", 20), ("Ballroom", 14), ("Ballistic", 12)));
        list.Add(S(CategorySports, "Name a team sport with 5 or 6 players on the court/ice.", false,
            ("Basketball", 46), ("Ice Hockey", 32), ("Volleyball", 22)));
        list.Add(S(CategorySports, "Name something people shout when they win BINGO.", false,
            ("'BINGO!'", 64), ("'YES!'", 18), ("'FINALLY!'", 10), ("'WOOHOO!'", 8)));
        list.Add(S(CategorySports, "Name a sport where athletes wear white.", false,
            ("Tennis (Wimbledon)", 38), ("Baseball", 24), ("Fencing", 16), ("Karate / Martial Arts", 14), ("Cricket", 8)));
        list.Add(S(CategorySports, "Name something you find in a casino.", false,
            ("Slot Machines", 36), ("Blackjack / Poker Tables", 28), ("Roulette Wheel", 16), ("Free Drinks / Bar", 12), ("Security", 8)));
        list.Add(S(CategorySports, "Name a famous boxing or UFC legend.", false,
            ("Muhammad Ali", 40), ("Mike Tyson", 30), ("Conor McGregor", 14), ("Floyd Mayweather", 10), ("George Foreman", 6)));
        list.Add(S(CategorySports, "Name a game played with dice.", false,
            ("Craps", 34), ("Yahtzee", 30), ("Monopoly", 18), ("Backgammon", 10), ("Liar's Dice", 8)));
        list.Add(S(CategorySports, "Name something fans buy at a stadium.", false,
            ("Beer", 34), ("Hot Dog", 26), ("Jersey / Hat", 20), ("Popcorn / Peanuts", 12), ("Foam Finger", 8)));
        list.Add(S(CategorySports, "Name a sport that doesn't use a ball.", false,
            ("Swimming", 28), ("Boxing / Wrestling", 24), ("Track & Field", 20), ("Ice Hockey", 16), ("Gymnastics", 12)));
        list.Add(S(CategorySports, "Name something people do after winning a championship.", false,
            ("Spray Champagne", 32), ("Hold Trophy", 26), ("Parade", 18), ("Go to Disney World", 14), ("Cry", 10)));
        list.Add(S(CategorySports, "Name a popular bar trivia category.", false,
            ("Music", 30), ("Movies / TV", 26), ("Sports", 20), ("History", 14), ("Geography", 10)));
        list.Add(S(CategorySports, "Name a piece of equipment used in tennis.", false,
            ("Racket", 44), ("Tennis Ball", 30), ("Net", 16), ("Headband / Sweatband", 10)));
        list.Add(S(CategorySports, "Name a reason someone leaves a bar early.", false,
            ("Tired / Work Tomorrow", 34), ("Too Crowded / Loud", 24), ("Had Enough to Drink", 20), ("Babysitter", 12), ("Bad Music", 10)));
        list.Add(S(CategorySports, "Name a famous NFL quarterback.", false,
            ("Tom Brady", 40), ("Patrick Mahomes", 26), ("Peyton Manning", 16), ("Aaron Rodgers", 10), ("Joe Montana", 8)));
        list.Add(S(CategorySports, "Name a game played on a table.", false,
            ("Ping Pong / Table Tennis", 34), ("Pool / Billiards", 30), ("Air Hockey", 20), ("Foosball", 16)));
        list.Add(S(CategorySports, "Name something people do to celebrate a touchdown.", false,
            ("Spike the Ball", 34), ("Dance", 28), ("Chest Bump / High Five", 20), ("Cheer / Yell", 18)));
        list.Add(S(CategorySports, "Name a classic drinking game.", false,
            ("Beer Pong", 44), ("Flip Cup", 26), ("Kings Cup", 16), ("Never Have I Ever", 14)));

        // =========================================================================
        // 7. RELATIONSHIPS & DATING (38 surveys)
        // =========================================================================
        list.Add(S(CategoryRelationships, "Name something people do to impress a first date.", false,
            ("Dress Up Nice", 32), ("Pay for Dinner", 24), ("Clean Car / Home", 18), ("Wear Perfume / Cologne", 14), ("Listen / Ask Questions", 12)));
        list.Add(S(CategoryRelationships, "Name a common reason couples argue.", false,
            ("Money", 34), ("Chores / Messiness", 26), ("In-Laws / Family", 16), ("What to Eat", 14), ("Phone Time", 10)));
        list.Add(S(CategoryRelationships, "Name a terrible place for a first date.", false,
            ("Fast Food", 32), ("Movie Theater (Can't Talk)", 24), ("Parents' House", 18), ("Funeral / Hospital", 14), ("Gym", 12)));
        list.Add(S(CategoryRelationships, "Name something people check on someone's dating profile.", false,
            ("Photos", 42), ("Bio / Age", 24), ("Job / Education", 14), ("Height", 12), ("Kids / Pets", 8)));
        list.Add(S(CategoryRelationships, "Name a classic wedding gift.", false,
            ("Cash / Check", 36), ("Toaster / Blender", 24), ("Dishes / Towels", 18), ("Wine Glasses", 12), ("Gift Card", 10)));
        list.Add(S(CategoryRelationships, "Name something couples fight over in bed.", false,
            ("Blankets / Covers", 40), ("Snoring", 28), ("Temperature / Fan", 18), ("Space / Hogging Bed", 14)));
        list.Add(S(CategoryRelationships, "Name a sign someone is into you.", false,
            ("Eye Contact / Smiling", 32), ("Texts Back Fast", 26), ("Laughs at Your Jokes", 20), ("Touches Your Arm", 12), ("Asks to Hang Out", 10)));
        list.Add(S(CategoryRelationships, "Name something you should NEVER say to your partner.", false,
            ("'Calm down'", 34), ("'You look tired'", 24), ("Ex's Name", 22), ("'Whatever'", 12), ("'You're acting like your mom'", 8)));
        list.Add(S(CategoryRelationships, "Name a classic anniversary gift.", false,
            ("Jewelry", 32), ("Flowers", 26), ("Dinner Date", 20), ("Vacation / Trip", 12), ("Watch", 10)));
        list.Add(S(CategoryRelationships, "Name something people lie about on dating apps.", false,
            ("Height", 34), ("Age", 26), ("Weight / Old Photos", 22), ("Job / Income", 18)));
        list.Add(S(CategoryRelationships, "Name a romantic movie everyone knows.", false,
            ("Titanic", 34), ("The Notebook", 30), ("Pretty Woman", 16), ("Ghost", 10), ("Dirty Dancing", 10)));
        list.Add(S(CategoryRelationships, "Name something people do right after a breakup.", false,
            ("Eat Ice Cream", 30), ("Cry", 26), ("Block / Unfollow Ex", 20), ("Go Out with Friends", 14), ("Change Haircut", 10)));
        list.Add(S(CategoryRelationships, "Name a pet name couples call each other.", false,
            ("Babe / Baby", 38), ("Honey", 24), ("Sweetheart", 16), ("Love", 12), ("Darling", 10)));
        list.Add(S(CategoryRelationships, "Name something you notice when meeting your partner's parents.", false,
            ("How Clean the House Is", 30), ("How They Treat Each Other", 24), ("Family Photos", 18), ("Food / Hospitality", 16), ("Questions They Ask", 12)));
        list.Add(S(CategoryRelationships, "Name a reason someone might cancel a date.", false,
            ("Sick", 34), ("Work / Emergency", 28), ("Cold Feet / Nervous", 18), ("Car Trouble", 12), ("Another Date", 8)));
        list.Add(S(CategoryRelationships, "Name something couples do together on weekends.", false,
            ("Go Out to Eat", 30), ("Watch Movies / Netflix", 26), ("Run Errands / Shop", 20), ("Sleep In", 14), ("Visit Family", 10)));
        list.Add(S(CategoryRelationships, "Name a red flag on a first date.", false,
            ("Rude to Waiter", 38), ("Talks About Ex", 26), ("On Phone the Whole Time", 20), ("Late Without Texting", 16)));
        list.Add(S(CategoryRelationships, "Name something people do at a wedding reception.", false,
            ("Dance", 36), ("Eat / Cake", 24), ("Drink / Toast", 22), ("Catch Bouquet / Garter", 10), ("Photo Booth", 8)));
        list.Add(S(CategoryRelationships, "Name a place people propose marriage.", false,
            ("Beach", 30), ("Restaurant", 24), ("Vacation / Paris", 20), ("Park / Hike", 14), ("Home", 12)));
        list.Add(S(CategoryRelationships, "Name something a groom forgets on his wedding day.", false,
            ("The Rings", 44), ("Vows / Speech", 24), ("Boutonniere / Tie", 16), ("Marriage License", 16)));
        list.Add(S(CategoryRelationships, "Name a reason couples go to therapy.", false,
            ("Communication", 42), ("Trust / Infidelity", 28), ("Money", 16), ("Parenting", 14)));
        list.Add(S(CategoryRelationships, "Name something people do when they're nervous before a date.", false,
            ("Change Outfits 5 Times", 34), ("Check Mirror", 24), ("Text Friends", 18), ("Sweat / Pace", 14), ("Have a Drink", 10)));
        list.Add(S(CategoryRelationships, "Name a classic honeymoon destination.", false,
            ("Hawaii", 34), ("Caribbean / Jamaica", 26), ("Paris / Italy", 20), ("Mexico / Cancun", 12), ("Bora Bora", 8)));
        list.Add(S(CategoryRelationships, "Name something people keep from an old relationship.", false,
            ("Hoodie / Sweatshirt", 34), ("Photos", 26), ("Jewelry", 20), ("Gifts", 12), ("Pets", 8)));
        list.Add(S(CategoryRelationships, "Name a topic to avoid on a first date.", false,
            ("Exes", 34), ("Politics", 28), ("Religion", 18), ("Money / Salary", 12), ("Marriage / Kids", 8)));
        list.Add(S(CategoryRelationships, "Name something couples share.", false,
            ("Bed", 30), ("Bank Account", 24), ("Netflix / Streaming", 20), ("Food", 16), ("Car", 10)));
        list.Add(S(CategoryRelationships, "Name a way people celebrate an engagement.", false,
            ("Call Family / Friends", 34), ("Post Ring Photo", 28), ("Champagne Toast", 20), ("Engagement Party", 18)));
        list.Add(S(CategoryRelationships, "Name something people do to get over a crush.", false,
            ("Date Someone Else", 32), ("Focus on Work / Hobbies", 26), ("Avoid Them", 22), ("Talk to Friends", 20)));
        list.Add(S(CategoryRelationships, "Name a chore couples trade off doing.", false,
            ("Dishes", 34), ("Taking Out Trash", 26), ("Cooking", 20), ("Laundry", 12), ("Walking the Dog", 8)));
        list.Add(S(CategoryRelationships, "Name a quality people look for in a partner.", false,
            ("Sense of Humor", 34), ("Honesty / Trust", 26), ("Kindness", 20), ("Loyalty", 12), ("Good Looks", 8)));
        list.Add(S(CategoryRelationships, "Name something people do on a double date.", false,
            ("Go to Dinner", 38), ("Bowling / Mini Golf", 24), ("Go to a Bar", 20), ("Game Night", 18)));
        list.Add(S(CategoryRelationships, "Name a reason someone might ghost another person.", false,
            ("Lost Interest", 38), ("Met Someone Else", 24), ("Too Busy / Awkward", 20), ("Red Flags", 18)));
        list.Add(S(CategoryRelationships, "Name something people do when they miss their partner.", false,
            ("Text / Call Them", 42), ("Look at Photos", 24), ("Wear Their Shirt", 18), ("Hug Pillow", 16)));
        list.Add(S(CategoryRelationships, "Name a classic love song.", false,
            ("Unchained Melody", 28), ("I Will Always Love You", 26), ("Can't Help Falling in Love", 24), ("At Last", 22)));
        list.Add(S(CategoryRelationships, "Name something people do on a staycation.", false,
            ("Sleep In", 32), ("Order Takeout", 26), ("Watch Movies", 22), ("Explore Local Spots", 20)));
        list.Add(S(CategoryRelationships, "Name a reason someone might renew their vows.", false,
            ("Milestone Anniversary (10/25/50)", 44), ("Overcame Hard Times", 24), ("Second Celebration / Party", 18), ("Kids Can Attend", 14)));
        list.Add(S(CategoryRelationships, "Name something people buy for a romantic evening at home.", false,
            ("Wine / Champagne", 34), ("Candles", 26), ("Steak / Nice Dinner", 22), ("Dessert / Chocolate", 18)));
        list.Add(S(CategoryRelationships, "Name a way people meet their spouse.", false,
            ("Through Friends", 30), ("Online / Dating App", 28), ("At Work", 20), ("School / College", 12), ("At a Bar", 10)));

        // =========================================================================
        // 8. ADULTS ONLY (18+ / CHEEKY) (40 surveys)
        // =========================================================================
        list.Add(S(CategoryAdultsOnly, "Name something people hide when their parents visit.", true,
            ("Adult Toys / Lingerie", 34), ("Alcohol / Empty Bottles", 26), ("Messy Laundry", 18), ("ash / Smoking Gear", 12), ("Strange Art / Posters", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a terrible thing to say during intimacy.", true,
            ("Someone Else's Name", 46), ("'Are you done yet?'", 22), ("'I'm hungry'", 14), ("'Did you lock the door?'", 10), ("'You remind me of my ex'", 8)));
        list.Add(S(CategoryAdultsOnly, "Name something people do in a hotel room that they wouldn't do at home.", true,
            ("Walk Around Naked", 34), ("Jump on the Bed", 24), ("Leave Towels on the Floor", 20), ("Order Room Service", 12), ("Use All the Hot Water", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a body part people get waxed.", true,
            ("Legs", 32), ("Bikini / Brazilian", 28), ("Eyebrows", 18), ("Chest / Back", 12), ("Upper Lip", 10)));
        list.Add(S(CategoryAdultsOnly, "Name something you might find in a bachelor or bachelorette party bag.", true,
            ("Shot Glasses", 30), ("Novelty Straws / Props", 24), ("Advil / Hangover Cure", 20), ("Condoms", 14), ("Sash / Tiara", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone wakes up in a stranger's bed.", true,
            ("Too Much Tequila / Alcohol", 44), ("Great Party / Hookup", 24), ("Wrong Hotel Room", 16), ("Lost a Bet", 16)));
        list.Add(S(CategoryAdultsOnly, "Name something people fake.", true,
            ("Orgasm", 42), ("Smiling / Happiness", 22), ("Being Sick", 16), ("Laughing at a Joke", 12), ("Being Asleep", 8)));
        list.Add(S(CategoryAdultsOnly, "Name a place people join the 'Mile High' or 'Public' club.", true,
            ("Airplane Bathroom", 36), ("Backseat of a Car", 26), ("Beach at Night", 16), ("Hot Tub / Pool", 12), ("Movie Theater", 10)));
        list.Add(S(CategoryAdultsOnly, "Name something that ruins the mood in the bedroom.", true,
            ("Pet Jumping on the Bed", 32), ("Phone Ringing / Work Call", 24), ("Kids Knocking", 20), ("Bad Breath / Odor", 14), ("Leg Cramp", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a euphemism for 'going to the bathroom'.", true,
            ("Powder My Nose", 28), ("Drop the Kids Off", 22), ("See a Man About a Horse", 20), ("Number 1 / Number 2", 18), ("Take a Leak", 12)));
        list.Add(S(CategoryAdultsOnly, "Name something people do after one too many drinks.", true,
            ("Text Their Ex", 34), ("Dance on a Table", 24), ("Sing Karaoke Badly", 18), ("Order Fast Food", 14), ("Overshare Secrets", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a piece of clothing people take off first when they get home.", true,
            ("Bra", 36), ("Shoes", 26), ("Pants", 22), ("Socks", 10), ("Work Shirt / Tie", 6)));
        list.Add(S(CategoryAdultsOnly, "Name something people search in 'Incognito / Private' browser mode.", true,
            ("Adult Websites", 48), ("Embarrassing Medical Symptoms", 22), ("Surprise Gifts", 16), ("Stalking an Ex", 14)));
        list.Add(S(CategoryAdultsOnly, "Name a cheeky nickname for breasts.", true,
            ("The Girls", 34), ("Boobs / Boobies", 28), ("Melons", 16), ("Tatas", 12), ("Twins", 10)));
        list.Add(S(CategoryAdultsOnly, "Name something you'd be embarrassed for your boss to see on your phone.", true,
            ("Spicy / Nude Photos", 38), ("Texts Complaining About Boss", 26), ("Dating App", 18), ("Job Search", 10), ("Memes", 8)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone buys handcuffs NOT for police work.", true,
            ("Bedroom Fun / Kink", 54), ("Halloween Costume", 22), ("Bachelorette Party", 14), ("Prank", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a drink that gets people in trouble on a night out.", true,
            ("Tequila", 44), ("Long Island Iced Tea", 22), ("Jägermeister / Fireball", 18), ("Vodka Red Bull", 16)));
        list.Add(S(CategoryAdultsOnly, "Name something people do in a hot tub.", true,
            ("Drink", 34), ("Make Out / Fool Around", 28), ("Relax / Chat", 22), ("Take Selfies", 16)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone might walk into a room naked.", true,
            ("Just Got Out of Shower", 42), ("Forgot a Towel", 24), ("Partner Is There", 20), ("Thought No One Was Home", 14)));
        list.Add(S(CategoryAdultsOnly, "Name something people lie about regarding their past.", true,
            ("Number of Partners ('Body Count')", 40), ("Wild Party Stories", 24), ("Getting Arrested / Tickets", 18), ("Age", 18)));
        list.Add(S(CategoryAdultsOnly, "Name a vegetable or fruit that looks suggestive.", true,
            ("Banana", 36), ("Eggplant", 30), ("Cucumber / Zucchini", 20), ("Peach", 14)));
        list.Add(S(CategoryAdultsOnly, "Name something people keep in their bedside drawer.", true,
            ("Condoms / Protection", 34), ("Adult Toy", 28), ("Lotion / Lube", 20), ("Lip Balm", 10), ("Earplugs", 8)));
        list.Add(S(CategoryAdultsOnly, "Name a terrible pickup line.", true,
            ("'Did it hurt when you fell from heaven?'", 36), ("'Are you a parking ticket?'", 24), ("'Come here often?'", 22), ("'Nice shoes...'", 18)));
        list.Add(S(CategoryAdultsOnly, "Name something people do at a strip club.", true,
            ("Throw Dollar Bills", 42), ("Buy Drinks", 26), ("Get a Lap Dance", 22), ("Watch the Stage", 10)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone might have a 'Walk of Shame' the next morning.", true,
            ("Wearing Last Night's Party Outfit", 42), ("Messy Hair / Makeup", 26), ("Holding Heels", 18), ("Ordering an Uber at 7 AM", 14)));
        list.Add(S(CategoryAdultsOnly, "Name something people say when they're hungover.", true,
            ("'I'm never drinking again'", 48), ("'What happened last night?'", 24), ("'I need greasy food'", 16), ("'Turn off the lights'", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a place people get a tattoo they only show in private.", true,
            ("Butt / Hip", 36), ("Lower Back", 26), ("Chest / Ribcage", 20), ("Upper Thigh", 18)));
        list.Add(S(CategoryAdultsOnly, "Name something people do when they're home completely alone.", true,
            ("Walk Around Naked", 36), ("Sing / Dance Loudly", 26), ("Eat Straight from Fridge", 20), ("Leave Bathroom Door Open", 18)));
        list.Add(S(CategoryAdultsOnly, "Name a cheeky excuse for why you're late to brunch.", true,
            ("'Got lucky / Overslept'", 34), ("'Hungover'", 30), ("'Traffic'", 20), ("'Lost my pants'", 16)));
        list.Add(S(CategoryAdultsOnly, "Name something people compare size on.", true,
            ("TVs", 28), ("Cars / Trucks", 24), ("Body Parts", 22), ("Rings / Diamonds", 14), ("Fish Caught", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a song that makes people dance provocatively.", true,
            ("'Pony' (Ginuwine)", 34), ("'Pour Some Sugar on Me'", 24), ("'WAP' / 'Get Low'", 22), ("'Careless Whisper'", 20)));
        list.Add(S(CategoryAdultsOnly, "Name something you shouldn't do right after eating spicy wings.", true,
            ("Touch Your Eyes", 44), ("Go to the Bathroom Without Washing", 26), ("Kiss Someone", 18), ("Touch Sensitive Areas", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone deletes a text thread.", true,
            ("Cheating / Flirting", 42), ("Embarrassing Drunk Texts", 28), ("Ex-Partner", 18), ("Surprise Party", 12)));
        list.Add(S(CategoryAdultsOnly, "Name something people wear to feel sexy.", true,
            ("Lingerie", 40), ("Black Dress / Suit", 24), ("Heels", 18), ("Perfume / Cologne", 10), ("Nothing", 8)));
        list.Add(S(CategoryAdultsOnly, "Name a question you'd play in 'Truth or Dare'.", true,
            ("'Who is your crush?'", 34), ("'Have you ever cheated?'", 26), ("'What's your wildest hookup?'", 22), ("'How many people?'", 18)));
        list.Add(S(CategoryAdultsOnly, "Name something people do in the backseat of a parked car.", true,
            ("Make Out / Hook Up", 54), ("Talk / Listen to Music", 20), ("Nap", 14), ("Eat Fast Food", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a reason someone might lock the bedroom door.", true,
            ("Intimacy / Romance", 46), ("Wrapping Gifts", 22), ("Changing Clothes", 18), ("Peace & Quiet", 14)));
        list.Add(S(CategoryAdultsOnly, "Name something people do on a 'Hall Pass' celebrity list.", true,
            ("Pick a Movie Star", 42), ("Pick a Singer", 28), ("Argue Over Who's Hotter", 18), ("Joke About It", 12)));
        list.Add(S(CategoryAdultsOnly, "Name a cheeky gift you'd find in a gag gift exchange.", true,
            ("Fuzzy Handcuffs", 30), ("Adult-Shaped Pasta / Candy", 26), ("Toilet Paper / Gag Book", 22), ("Boxers with Hearts", 12), ("Shot Roulette", 10)));
        list.Add(S(CategoryAdultsOnly, "Name something people yell during a wild night in Vegas.", true,
            ("'WHAT HAPPENS IN VEGAS...'", 38), ("'JACKPOT!'", 24), ("'SHOTS!'", 22), ("'DOUBLE DOWN!'", 16)));

        // =========================================================================
        // 9. CLASSIC TV SHOW FAVORITES (48 authentic game-night surveys)
        // =========================================================================
        list.Add(S(CategoryClassicTv, "Name an occupation that begins with the letter 'J'.", false,
            ("Janitor", 62), ("Judge / Justice", 19), ("Jeweler", 5), ("Jockey", 4), ("Journalist", 4), ("Juggler", 3)));
        list.Add(S(CategoryClassicTv, "If you're obsessed with yourself, name a place you'd keep your picture.", false,
            ("Home / Over My Bed", 44), ("Wallet", 28), ("At Work / On Desk", 12), ("Computer / Facebook", 6), ("Car / Dashboard", 5), ("Cell Phone Screen", 3)));
        list.Add(S(CategoryClassicTv, "Name something that starts with the word 'chow'.", false,
            ("Chow Mein", 57), ("Chowder", 12), ("Chowhound", 8), ("Chow Chow", 8), ("Chow Down", 6), ("Chowtime", 6)));
        list.Add(S(CategoryClassicTv, "Name something that has to be licked.", false,
            ("Lollipop", 33), ("Ice Cream / Cone", 32), ("Stamp", 11), ("Popsicle", 10), ("Envelope", 9), ("Your Lips", 2)));
        list.Add(S(CategoryClassicTv, "When you call in sick, name something you do to make it believable.", false,
            ("Cough", 68), ("Hoarse / Weak Voice", 18), ("Fake Puke", 3), ("Moan / Groan", 3), ("Go to Doctor / Get Note", 2), ("Sneeze / Sniffle", 2)));
        list.Add(S(CategoryClassicTv, "Name something a man polishes until it shines.", false,
            ("His Car / Truck", 46), ("His Shoes / Boots", 43), ("His Watch", 4), ("His Tools", 3), ("His Gun", 2), ("His Face / Head", 2)));
        list.Add(S(CategoryClassicTv, "Name something that's described as sharp.", false,
            ("Knife", 69), ("Needle", 8), ("Tack", 7), ("Pencil", 5), ("Razor Blade", 5), ("Intelligence", 3)));
        list.Add(S(CategoryClassicTv, "Name something that might bite you for which you would require medical attention.", false,
            ("Snake / Rattlesnake", 48), ("Bug / Brown Recluse", 22), ("Dog", 20), ("Alligator", 2), ("Raccoon", 2), ("Rat", 2)));
        list.Add(S(CategoryClassicTv, "Name something that could be made of gold in a billionaire's bathroom.", false,
            ("Toilet / Seat", 44), ("Faucet / Sink", 34), ("Shower / Tub", 16), ("Toilet Paper Holder", 3), ("Razor", 2)));
        list.Add(S(CategoryClassicTv, "Name something that can be inflated or deflated.", false,
            ("Tire / Inner Tube", 33), ("Ball / Football", 26), ("Ego / Emotions", 18), ("Balloon", 13), ("Air Mattress", 8)));
        list.Add(S(CategoryClassicTv, "Name the most useful body part that begins with the letter 'L'.", false,
            ("Legs", 77), ("Lips", 12), ("Lungs", 6), ("Liver", 4)));
        list.Add(S(CategoryClassicTv, "Name something a person might want out of.", false,
            ("Relationship", 48), ("Prison", 16), ("Contract / Lease", 14), ("Job", 7), ("Jury Duty", 5), ("The Car", 2), ("The Mafia", 2)));
        list.Add(S(CategoryClassicTv, "Name the circus performer that probably has the shortest lifespan.", false,
            ("Animal Tamer", 40), ("Acrobat / Tightrope", 31), ("Clown", 5), ("Fire-Eater / Thrower", 5), ("Animal", 5), ("Bearded Lady", 4), ("Human Cannonball", 4)));
        list.Add(S(CategoryClassicTv, "Name something that people do when they win big on 'Family Feud'.", false,
            ("Scream / Cheer", 44), ("Jump / Chest Bump", 28), ("Spend / Blow It", 21), ("Dance", 3), ("Hug the Host", 2)));
        list.Add(S(CategoryClassicTv, "Name something an athlete might break.", false,
            ("Bone / Body Part", 80), ("A Record", 16), ("Bat / Equipment", 2), ("Rules / The Law", 2)));
        list.Add(S(CategoryClassicTv, "Name a place where you don't like people walking in on you unannounced.", false,
            ("Bathroom", 76), ("My Bedroom", 15), ("My House", 7), ("Work / Office", 2)));
        list.Add(S(CategoryClassicTv, "Name something employees look forward to on Fridays.", false,
            ("Leaving / The Weekend", 60), ("Paycheck", 17), ("Happy Hour / Drinks", 14), ("Casual Dress", 9)));
        list.Add(S(CategoryClassicTv, "Name a famous person with the initials M.J.", false,
            ("Michael Jackson", 54), ("Michael Jordan", 37), ("Magic Johnson", 6), ("Mick Jagger", 3)));
        list.Add(S(CategoryClassicTv, "Name something that might take a dive.", false,
            ("Stock Market", 49), ("Bird / Swan", 13), ("Swimmer / Diver", 11), ("Boxer / Wrestler", 9), ("Airplane", 6)));
        list.Add(S(CategoryClassicTv, "Name something people ask you to smell.", false,
            ("Perfume / Cologne", 30), ("Food / Milk", 30), ("Flowers / Rose", 27), ("Their Finger", 5)));
        list.Add(S(CategoryClassicTv, "Name a question that employees in a company are encouraged not to ask each other.", false,
            ("How Much Do You Make?", 62), ("How Old Are You?", 14), ("Are You Married?", 9), ("Like Guys or Girls?", 5), ("Go on a Date?", 3), ("Hate Your Job?", 2)));
        list.Add(S(CategoryClassicTv, "Name something you do around the campfire that makes you feel like a kid again.", false,
            ("Cook / Eat S'mores", 66), ("Sing", 14), ("Talk / Ghost Story", 11), ("Smoke", 3), ("Play in the Fire", 2)));
        list.Add(S(CategoryClassicTv, "Name a city that you'd hate to be in during a major blackout.", false,
            ("New York City", 58), ("Los Angeles", 18), ("Chicago", 13), ("Detroit", 3), ("Las Vegas", 3)));
        list.Add(S(CategoryClassicTv, "Name something you do in the shower that starts with the letter 'S'.", false,
            ("Sing", 33), ("Shave", 28), ("Shampoo", 18), ("Soap", 10), ("Shower", 2)));
        list.Add(S(CategoryClassicTv, "Give me another way people say 'broke'.", false,
            ("Busted", 22), ("Tapped Out", 21), ("Poor", 13), ("Spent", 12), ("Bankrupt", 11)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: '____ your fingers'.", false,
            ("Cross", 22), ("Lick", 20), ("Snap", 17), ("Wiggle", 8), ("Count / Count On", 7)));
        list.Add(S(CategoryClassicTv, "Name a place where you see people squirming in their seats.", false,
            ("Theater / Movies", 27), ("Church", 18), ("Dentist / Doctor", 12), ("Court", 9), ("Airplane", 5)));
        list.Add(S(CategoryClassicTv, "Name something that should not be on your lap when you're driving.", false,
            ("Baby / Child", 25), ("Dog / Pet", 21), ("Food / Drink / Coffee", 21), ("Cell Phone", 15), ("Lover", 15), ("Laptop", 3)));
        list.Add(S(CategoryClassicTv, "When you were a kid, name a specific place you knew monsters were hiding.", false,
            ("Under Bed", 45), ("Closet", 36), ("Basement", 7), ("Attic", 2), ("Woods / Mountains", 2), ("Under Stairs", 2)));
        list.Add(S(CategoryClassicTv, "Name something lottery winners probably worry about.", false,
            ("Greedy Friends / Family", 37), ("Taxes", 25), ("Theft / Crime Target", 21), ("Losing Anonymity", 4), ("Losing Ticket", 4), ("Salespeople", 3)));
        list.Add(S(CategoryClassicTv, "Name something you'd do if you saw a coworker sleeping on the job.", false,
            ("Wake / Scare Them", 61), ("Laugh", 8), ("Ignore / Let Them Be", 8), ("Join Them", 7), ("Tell Boss", 7), ("Take Pic / Video", 5), ("Draw on Them", 4)));
        list.Add(S(CategoryClassicTv, "You're in a buffet line and see someone sneezing close to the food. What do you do?", false,
            ("Leave / Not Eat", 43), ("Avoid Area / Food", 34), ("Complain to Staff", 10), ("Confront Them", 5), ("Offer a Tissue", 2), ("Gag / Barf", 2), ("Make a Face", 2)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: 'I'm so excited, I could ____!'", false,
            ("Scream / Shout", 47), ("Pee / Wet Myself", 17), ("Burst / Explode", 10), ("Cry", 7), ("Die", 4), ("Spit", 4), ("Jump", 4)));
        list.Add(S(CategoryClassicTv, "Name a good place to go when you want to cry.", false,
            ("Bed / Bedroom", 46), ("Shower / Bathroom", 27), ("Movie Theater", 9), ("My Car", 4), ("A Friend's House", 3), ("In a Closet", 2), ("The Woods", 2)));
        list.Add(S(CategoryClassicTv, "Name something you won't clean until it looks dirty.", false,
            ("My Car", 31), ("My Shoes / Clothes", 31), ("My Toilet", 21), ("My Windows", 12), ("My Sink", 3)));
        list.Add(S(CategoryClassicTv, "Name something that might be sold at a funeral home's going-out-of-business sale.", false,
            ("Coffins / Caskets", 78), ("Urns", 7), ("Furniture / Pews", 7), ("Hearse", 3), ("Flowers / Wreaths", 2)));
        list.Add(S(CategoryClassicTv, "Name something an indoor cat hates watching outdoor cats chase from the window.", false,
            ("Birds", 50), ("Mice / Rats", 24), ("Squirrels", 15), ("Small Dogs", 3), ("Other Cats", 2)));
        list.Add(S(CategoryClassicTv, "Name something people spit on when they talk.", false,
            ("Other People", 46), ("Ground / Floor", 28), ("Food / Table", 7), ("Own Hands", 6), ("Cell Phone", 6)));
        list.Add(S(CategoryClassicTv, "Name something that might be called a nail-biter.", false,
            ("Movie / TV Show / Book", 37), ("Sporting Event", 36), ("Nervous Person", 13), ("Test Result", 4), ("Roller Coaster", 3)));
        list.Add(S(CategoryClassicTv, "Name something people do in the mud.", false,
            ("Wrestle / Fight", 48), ("Play / Roll / Jump", 24), ("Drive ATVs / Trucks", 8), ("Get Stuck / Sink", 7), ("Mud Bath", 5)));
        list.Add(S(CategoryClassicTv, "What would you do at a fancy restaurant if your credit card was declined?", false,
            ("Run / Dine & Dash", 20), ("Use Another Card", 20), ("Pay Cash / Hit ATM", 18), ("Cry / Act Embarrassed", 16), ("Wash Dishes / Work", 9)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: 'Pack of ____'.", false,
            ("Wolves", 42), ("Gum", 17), ("Cigarettes / Smokes", 12), ("Cards", 5), ("Lies", 5)));
        list.Add(S(CategoryClassicTv, "You might tell someone, 'Give me a ____'?", false,
            ("Break", 42), ("Hug", 9), ("Kiss", 9), ("Minute / Second", 8), ("Hand", 7)));
        list.Add(S(CategoryClassicTv, "Name a weather condition that would be a good name for a wrestler.", false,
            ("Tornado", 19), ("Stormy / Storm", 18), ("Thunder / Thunderstorm", 16), ("Hurricane", 12), ("Tsunami", 6)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: 'Blood ____'.", false,
            ("Blood Bank", 50), ("Blood Brother / Sister", 6), ("Bloodbath", 5), ("Bloodsucker", 3), ("Bloodline", 3)));
        list.Add(S(CategoryClassicTv, "Name a place you'd go to visit, but wouldn't want to work at.", false,
            ("Restaurant", 24), ("Store / Mall", 19), ("Bar / Nightclub", 7), ("Amusement Park", 7), ("Zoo", 5)));
        list.Add(S(CategoryClassicTv, "Name something we might have seen you eating when you were in kindergarten.", false,
            ("Cookies / Crackers", 14), ("Sandwich / PB&J", 14), ("Paste / Glue", 13), ("Candy", 12), ("Apple / Fruit", 9)));
        list.Add(S(CategoryClassicTv, "Name something of yours you regret not shopping around for before getting it.", false,
            ("Car / Truck", 28), ("House / Apartment", 8), ("Partner", 8), ("Clothes / Shoes", 8), ("Furniture / Mattress", 7)));

        // =========================================================================
        // 10. FUNNY & HILARIOUS (23 authentic game-night surveys)
        // =========================================================================
        list.Add(S(CategoryFunny, "Name something a housefly dies from that you'd hate to be the cause of your death.", false,
            ("Flyswatter", 74), ("Bug Spray", 6), ("Starvation", 5), ("Heat", 3), ("No Air", 3), ("Eating Garbage", 3), ("Drowning", 2), ("Flypaper", 2)));
        list.Add(S(CategoryFunny, "Name something a baby does that would be unacceptable in a roommate.", false,
            ("Cry at 3 AM", 39), ("Poop / Wet Self", 28), ("Puke on Me", 9), ("Burp Loudly", 8), ("Toss Food / Make Mess", 5), ("Fart", 4), ("Pee on Me", 3)));
        list.Add(S(CategoryFunny, "Name something done to nuts that Mr. Peanut's wife might do to him for cheating.", false,
            ("Crack / Smash Him", 74), ("Roast Him", 8), ("Chop Him to Bits", 7), ("Grind to Peanut Butter", 3), ("Boil Him", 2), ("Chew / Eat Him", 2)));
        list.Add(S(CategoryFunny, "Name something chickens do that you'd feel silly doing.", false,
            ("Cluck / Crow", 63), ("Lay Eggs", 16), ("Peck Ground to Eat", 15), ("Flap Wings", 3), ("Scratch the Dirt", 2)));
        list.Add(S(CategoryFunny, "Name someone at a funeral you'd be shocked to hear telling jokes.", false,
            ("The Clergy / Pastor", 41), ("Widow / Family", 36), ("The Corpse", 10), ("Funeral Director", 10), ("Stand-Up Comic", 2)));
        list.Add(S(CategoryFunny, "What would it be hard to do if you accidentally put on super glue instead of lipstick?", false,
            ("Eat", 38), ("Talk", 32), ("Kiss", 15), ("Breathe", 8), ("Take It Off", 7)));
        list.Add(S(CategoryFunny, "Name something you did every day in kindergarten that you wish you could do every day now.", false,
            ("Nap", 64), ("Play / Recess", 19), ("Color / Paint", 12), ("Get Free Snacks", 4)));
        list.Add(S(CategoryFunny, "Bodybuilders have biceps the size of a melon. What fruit is the size of yours?", false,
            ("Apple", 32), ("Lemon", 20), ("Orange", 18), ("Grapefruit", 13), ("Kumquat", 11), ("Plum", 4), ("Grape", 2)));
        list.Add(S(CategoryFunny, "Name someone whose call you might actually take when you're on the toilet.", false,
            ("Mom / Dad", 43), ("My Sweetie / Spouse", 29), ("Boss", 7), ("My Kid", 5), ("Sibling", 4), ("Best Friend", 4), ("Doctor", 3)));
        list.Add(S(CategoryFunny, "On vacation, you wanted a room with a view. Instead you ended up looking at:", false,
            ("A Brick Wall / Building", 76), ("A Parking Lot", 8), ("An Alley / Street", 5), ("Dumpster / Trash", 3), ("Each Other", 3)));
        list.Add(S(CategoryFunny, "If you could fly like a bird, name something you might poop on.", false,
            ("Car / Truck", 52), ("People / Politician", 23), ("Building", 20), ("People's Picnic Food", 3), ("Statue", 2)));
        list.Add(S(CategoryFunny, "The world's cheapest guy doesn't buy flowers on Valentine's Day — he gets them from:", false,
            ("Funeral / Cemetery", 42), ("Neighbor's / Date's Yard", 42), ("Field / Roadside", 10), ("Public Park", 3), ("Trash / Dumpster", 2)));
        list.Add(S(CategoryFunny, "Name something Santa Claus hopes is waiting for him when he gets home on Christmas Eve.", false,
            ("More Cookies / Food", 37), ("Mrs. Claus", 35), ("Cold Beverage", 16), ("Cozy Bed", 6), ("Antacid", 2)));
        list.Add(S(CategoryFunny, "Name a reason a snail might complain about his shell.", false,
            ("Too Small / Tight", 47), ("Too Heavy / Big", 34), ("Dirty / Stinks", 6), ("Too Hot", 5), ("Too Hard", 2)));
        list.Add(S(CategoryFunny, "Name an animal's droppings you might mistake for Raisinets.", false,
            ("Rabbit", 66), ("Deer", 9), ("Hamster", 7), ("Mouse / Rat", 5), ("Guinea Pig", 4)));
        list.Add(S(CategoryFunny, "Name a part of a vampire's daily routine.", false,
            ("Drink Blood / Bite", 50), ("Sleep All Day", 17), ("Brush / File Fangs", 17), ("Close Curtains", 4), ("Clean Coffin", 3)));
        list.Add(S(CategoryFunny, "Name something that would be fun to do if you were a ghost.", false,
            ("Scare Folks / My Ex", 56), ("Spy on People", 17), ("Walk Through Walls", 14), ("Fly", 6), ("Visit Friends / Family", 2)));
        list.Add(S(CategoryFunny, "At the nursing home Christmas party, someone left their false teeth in the what?", false,
            ("Punch Bowl / Glass", 68), ("Bathroom / Toilet", 10), ("Food / Dip", 8), ("Manger Scene", 3), ("Christmas Tree", 3)));
        list.Add(S(CategoryFunny, "Name something the farmer's pig might do to look more like her idol, Miss Piggy.", false,
            ("Makeup / Mascara", 46), ("Hairdo / Bow / Wig", 26), ("Wear Dress / Hat", 11), ("Take Bath / Shower", 7), ("Sing / Talk", 4), ("Shave", 2)));
        list.Add(S(CategoryFunny, "Name something that, if Steve Harvey wanted to give you, you would gladly accept.", false,
            ("Money", 77), ("A Kiss or Hug", 5), ("A Car", 5), ("A House", 3), ("Vacation", 2), ("Pageant Title", 2)));
        list.Add(S(CategoryFunny, "If you were trapped inside an ATM, name something you'd do to get people's attention.", false,
            ("Toss Cash Out", 25), ("Yell / Cuss", 24), ("Bang / Knock", 16), ("Slip SOS Note Out", 15), ("Withhold Money", 12), ("Sing", 2), ("Keep ATM Cards", 2)));
        list.Add(S(CategoryFunny, "Name something the world's richest dog might hire someone to do for them.", false,
            ("Scratch / Belly Rub", 18), ("Clean / Groom", 18), ("Scoop Poop", 18), ("Walk / Run Them", 17), ("Feed Them", 11), ("Play / Fetch", 9), ("Lick Them", 2)));
        list.Add(S(CategoryFunny, "Name something your dog does when 'Family Feud' comes on TV.", false,
            ("Barks / Howls", 47), ("Sleeps", 23), ("Hides / Leaves Room", 10), ("Eats", 5), ("Watches It", 5)));

        // =========================================================================
        // ADDITIONAL WIKIHOW FOOD, RELATIONSHIPS & KIDS SURVEYS (38 surveys)
        // =========================================================================
        list.Add(S(CategoryFood, "Name something that might be brewing.", false,
            ("Coffee", 37), ("Beer", 28), ("Tea", 17), ("Trouble", 8), ("A Storm", 5), ("A Plot", 3)));
        list.Add(S(CategoryFood, "Which of the Seven Dwarfs describes how you feel after a couple of drinks?", false,
            ("Happy", 56), ("Dopey", 25), ("Sleepy", 10), ("Bashful", 5), ("Grumpy", 3)));
        list.Add(S(CategoryFood, "Name a drink that's served both hot and cold.", false,
            ("Tea", 59), ("Coffee", 34), ("Milk", 3), ("Apple Cider", 3)));
        list.Add(S(CategoryFood, "Name a kind of ball that people chew.", false,
            ("Gumball", 81), ("Meatball", 6), ("Jawbreaker", 4), ("Cheese Ball", 2), ("Melon Ball", 2)));
        list.Add(S(CategoryFood, "Name a food you could eat every day for the rest of your life.", false,
            ("Pizza", 27), ("Ice Cream", 12), ("Pasta / Ramen", 8), ("Fruit", 8), ("Seafood / Sushi", 7)));
        list.Add(S(CategoryFood, "Name something edible that's spreadable.", false,
            ("Butter / Margarine", 35), ("Cheese", 23), ("Peanut Butter", 22), ("Jelly / Jam", 13), ("Chocolate", 2), ("Icing", 2)));
        list.Add(S(CategoryFood, "If a man lost his barbecue tongs, what might he use to flip his meat?", false,
            ("Fork", 49), ("Spatula", 28), ("Hands / Fingers", 16), ("Spade / Shovel", 2), ("Sticks", 2)));

        list.Add(S(CategoryRelationships, "Name a sign that your girlfriend might be turning into a cat.", false,
            ("Meows / Purrs", 37), ("Claws / Scratches", 21), ("Growing Whiskers", 18), ("Growing a Tail", 10), ("Eats Cat Food", 4), ("Hisses", 4), ("Getting Furry", 4), ("Uses Litter Box", 2)));
        list.Add(S(CategoryRelationships, "Roses are red, violets are blue — what kind of flowers do cheap guys buy you?", false,
            ("Daisies", 39), ("Carnations", 38), ("None / Invisible", 9), ("Tulips", 6), ("Plastic / Fake", 3), ("Dandelions", 3)));
        list.Add(S(CategoryRelationships, "Name something a guy might bring on a date to save money.", false,
            ("Coupon", 61), ("Own Food / Dinner", 23), ("Wine / Booze", 12), ("Gift / Reward Card", 3)));
        list.Add(S(CategoryRelationships, "If all US presidents were alive and single, which one would people most likely date?", false,
            ("John F. Kennedy", 41), ("Barack Obama", 25), ("Ronald Reagan", 13), ("Abraham Lincoln", 7), ("George Washington", 4), ("Thomas Jefferson", 3), ("Bill Clinton", 2)));
        list.Add(S(CategoryRelationships, "Name an event for which you'd hate to find yourself dateless.", false,
            ("Wedding", 42), ("New Year's Party", 20), ("Valentine's Day", 14), ("Prom", 11), ("Class Reunion", 10)));
        list.Add(S(CategoryRelationships, "Name a reason why making out in a car isn't such a good idea.", false,
            ("No Room / Cramped", 47), ("Caught by Police", 28), ("Fogs Up Windows", 9), ("Might Crash", 8), ("Too Cold / Weather", 2)));
        list.Add(S(CategoryRelationships, "Tell me a traffic sign that best describes your love life.", false,
            ("Stop", 37), ("Yield", 20), ("Slow", 9), ("Dead End", 5), ("Caution", 5)));
        list.Add(S(CategoryRelationships, "Name an Italian food that an Italian lover can make sound sexy.", false,
            ("Lasagna", 26), ("Spaghetti", 14), ("Pasta", 8), ("Pizza", 8), ("Linguine", 7)));
        list.Add(S(CategoryRelationships, "Name a way you can tell the couple in the car next to you is married.", false,
            ("They're Arguing", 38), ("Wedding Rings", 19), ("No Talking / Eye Contact", 15), ("Snuggling / Sitting Close", 10), ("Kid / Baby on Board", 10), ("Sitting Far Apart", 4)));
        list.Add(S(CategoryRelationships, "When someone you don't want to marry proposes, what excuse lets them down gently?", false,
            ("Not Ready / Too Soon", 45), ("Just Friends / Wrong Fit", 27), ("Not My Type", 10), ("Already Taken", 8), ("Against Marriage", 7)));
        list.Add(S(CategoryRelationships, "Name a one-word text someone sends to say they're breaking up.", false,
            ("Bye", 39), ("Done", 25), ("Over", 13), ("Adios", 5), ("Deuces", 4)));
        list.Add(S(CategoryRelationships, "Name something a woman can hug with no fear of being dumped.", false,
            ("Dog / Pet", 36), ("Stuffed Animal", 29), ("Baby / Child", 15), ("Pillow", 8), ("Tree", 8), ("Friend", 2)));
        list.Add(S(CategoryRelationships, "Name a breed of dog whose face looks like some of the guys you've dated.", false,
            ("Bulldog", 31), ("Pit Bull", 22), ("German Shepherd", 13), ("Boxer", 12), ("Doberman", 11), ("Pug", 9)));
        list.Add(S(CategoryRelationships, "Name the last place you'd expect to find true love.", false,
            ("Bar / Nightclub", 50), ("Work", 11), ("Prison", 9), ("Online", 7), ("Gas Station", 3)));
        list.Add(S(CategoryRelationships, "Name something a husband stopped doing so much of after getting married.", false,
            ("Buying Flowers / Gifts", 19), ("Complimenting", 16), ("Housework / Cooking", 13), ("Exercising", 11), ("Good Manners", 8)));

        list.Add(S(CategoryKids, "Name something kids line up for at school.", false,
            ("Lunch / Snack", 78), ("Recess", 12), ("Fire Drill", 5), ("School Bus", 4)));
        list.Add(S(CategoryKids, "Name a sea creature the Little Mermaid might hitch a ride on.", false,
            ("Dolphin / Porpoise", 24), ("Seahorse", 24), ("Whale / Orca", 19), ("Sea Turtle", 11), ("Fish / Shark", 10), ("Crab / Sebastian", 5), ("Octopus", 5)));
        list.Add(S(CategoryKids, "Tell me something a young child will definitely say during a long car trip.", false,
            ("'Are We There Yet?'", 64), ("'I Have to Pee!'", 27), ("'I'm Bored!'", 3), ("'I'm Hungry!'", 3), ("'I'm Tired!'", 2)));
        list.Add(S(CategoryKids, "Name a word that rhymes with 'honey'.", false,
            ("Money", 62), ("Bunny", 24), ("Funny", 7), ("Sunny", 6)));
        list.Add(S(CategoryKids, "Name an animal that, if it could talk, would say 'I'm all ears'.", false,
            ("Elephant", 46), ("Rabbit", 34), ("Dog / Hound", 9), ("Donkey / Mule", 3), ("Fox", 2), ("Mouse", 2)));
        list.Add(S(CategoryKids, "Name an activity that's easier to do when it's windy.", false,
            ("Fly a Kite", 89), ("Sail", 7), ("Surf", 2), ("Air-Dry Clothes", 2)));
        list.Add(S(CategoryKids, "Give me a word that rhymes with 'ladder'.", false,
            ("Bladder", 46), ("Madder / Matter", 14), ("Sadder", 12), ("Batter / Badder", 9), ("Fatter", 3)));
        list.Add(S(CategoryKids, "You'd be offended if your best friend told you that you need to get a:", false,
            ("Life", 27), ("Makeover / New Face", 23), ("Haircut", 7), ("New Outfit", 4), ("Shower / Bath", 4)));
        list.Add(S(CategoryKids, "Give me a 3-letter word that starts with the letter 'Z'.", false,
            ("Zoo", 40), ("Zip", 18), ("Zap", 15), ("Zen", 13), ("Zit", 13)));
        list.Add(S(CategoryKids, "Give me another way people say 'dad'.", false,
            ("Pop / Pops", 43), ("Father", 19), ("Daddy", 16), ("Papa / Pa", 16), ("Dada", 4)));
        list.Add(S(CategoryKids, "Name something specific that has a long neck.", false,
            ("Giraffe", 70), ("Ostrich", 10), ("Bottle", 4), ("Crane", 3), ("Swan", 3), ("Long-Stem Glass", 2)));
        list.Add(S(CategoryKids, "Name something you haven't worn since you were a baby.", false,
            ("Diaper", 80), ("Bib", 7), ("Onesie", 6), ("Booties", 4), ("Bonnet / Baby Hat", 2)));
        list.Add(S(CategoryKids, "Give me a word that rhymes with 'clock'.", false,
            ("Dock", 30), ("Sock", 15), ("Block", 13), ("Rock", 11), ("Stock", 6)));
        list.Add(S(CategoryKids, "Name something that's small and green.", false,
            ("A Pea", 29), ("Frog / Toad", 22), ("Leaf / Grass", 12), ("Dollar Bill", 4), ("Jalapeno", 4)));
        list.Add(S(CategoryKids, "Name an animal that doesn't have much personality.", false,
            ("Sloth", 31), ("Fish", 12), ("Turtle", 8), ("Slug / Snail", 7), ("Snake", 7)));
        list.Add(S(CategoryKids, "Give me a word that rhymes with 'crow'.", false,
            ("Bow", 14), ("Grow", 13), ("Mow", 11), ("Row", 10), ("Blow", 8)));

        // =========================================================================
        // 11. BUZZFEED AUTHENTIC TV SHOW COLLECTION (179 unique deduplicated surveys)
        // =========================================================================
        list.Add(S(CategoryClassicTv, "Name something that you might find in a bathtub.", false,
            ("Water", 44), ("Soap", 25), ("Rubber duck", 10), ("Shampoo", 7), ("Bubbles", 5)));
        list.Add(S(CategoryFunny, "What would you do if you saw a ghost?", false,
            ("Scream", 42), ("Talk to it", 24), ("Run", 18), ("Pray", 4), ("Faint", 3), ("Pinch myself", 3)));
        list.Add(S(CategoryPopCulture, "Name an artist you would avoid at karaoke if you can't sing.", false,
            ("Mariah Carey", 21), ("Whitney Houston", 18), ("Celine Dion", 15), ("Adele", 14), ("Taylor Swift", 3), ("Beyoncé", 3)));
        list.Add(S(CategoryPopCulture, "Name a genre of movie that's better on the big screen.", false,
            ("Action/superhero", 55), ("Science fiction", 15), ("Horror", 11), ("Wildlife/nature", 3)));
        list.Add(S(CategoryPopCulture, "Who'd be on your 'famous men named Steve' list?", false,
            ("Steve Harvey", 42), ("Steve Martin", 18), ("Steve Jobs", 14), ("Stevie Wonder", 4), ("Steven Tyler", 4)));
        list.Add(S(CategoryClassicTv, "Name something that can be inflated.", false,
            ("Balloon", 44), ("Tire", 25), ("Beach ball", 10), ("Ego", 7), ("Raft", 5)));
        list.Add(S(CategoryPopCulture, "What's a Shakespeare character an actor might name his pet after?", false,
            ("Romeo", 44), ("Hamlet", 17), ("Othello", 17), ("Caesar/Julius", 5), ("Puck", 3), ("Horatio", 2), ("Macbeth", 2), ("Juliet", 2)));
        list.Add(S(CategoryPopCulture, "Name a famous animated dog.", false,
            ("Snoopy", 47), ("Scooby-Doo", 20), ("Clifford", 9), ("Pluto", 8)));
        list.Add(S(CategoryClassicTv, "Name a part of your eyeball.", false,
            ("Iris", 61), ("Pupil", 13), ("Cornea", 12), ("Retina", 11)));
        list.Add(S(CategoryClassicTv, "Name something you might be referring to when you use the word 'joker.'", false,
            ("Playing card", 53), ("Person/jokester", 31), ("Batman villain/movie", 13), ("Steve Miller song", 3)));
        list.Add(S(CategoryClassicTv, "A cop pulls you over for speeding. What's an excuse you can give to get out of a ticket?", false,
            ("Emergency/Hospital", 40), ("Gotta potty", 29), ("Didn't realize", 15), ("Late for work", 7), ("Gas pedal stuck", 2), ("Date night/Anniversary", 2)));
        list.Add(S(CategoryPopCulture, "Name a living female singer who might shatter glass when she hits a high note.", false,
            ("Mariah Carey", 42), ("Adele", 17), ("Celine Dion", 8), ("Beyoncé", 5), ("Ariana Grande", 4), ("Lady Gaga", 3), ("Taylor Swift", 3)));
        list.Add(S(CategoryAdultsOnly, "If a man plays this instrument, he's probably good at making love:", true,
            ("Guitar", 39), ("Piano", 19), ("Drums", 11), ("Sax", 8), ("Violin/Fiddle", 8), ("Flute", 4), ("Harp", 4), ("Trumpet", 3)));
        list.Add(S(CategoryAdultsOnly, "We asked 100 men, name a place you would never take a first date.", true,
            ("Strip joint", 32), ("Tacky restaurant", 15), ("Parent's house", 14), ("Bar/Dance club", 9), ("Sports/Tractor pull", 9), ("Church", 5), ("Home/Bed", 3)));
        list.Add(S(CategoryAdultsOnly, "We asked 100 women, name something you'd do at the beach if you lost your bikini top.", true,
            ("Use towel", 48), ("Cross arms/Cup boobs", 17), ("Run home", 13), ("Flaunt it/Sunbathe", 7), ("Get in ocean", 6), ("Cry/Scream", 2), ("Make seaweed bikini", 2), ("Blush", 2)));
        list.Add(S(CategoryClassicTv, "Name a word or phrase that begins with the word 'double.'", false,
            ("Double Trouble", 64), ("Double Jeopardy", 9), ("Doublemint", 5), ("Double Down", 4)));
        list.Add(S(CategoryAdultsOnly, "Fill in the blank: My wife is like ice cream, they're both ___.", true,
            ("Delicious", 44), ("Sweet", 27), ("Cold/Frigid", 19), ("Creamy", 6), ("Lickable", 3)));
        list.Add(S(CategoryClassicTv, "Name something a man has that he loves to show off to other men:", false,
            ("Sweet wheels", 48), ("Smokin' babe", 16), ("Power tools", 7), ("Money/Bank account", 5), ("Muscles/Six pack", 4)));
        list.Add(S(CategoryWork, "Name something you turn on to relax after work.", false,
            ("TV/Movie", 55), ("Tunes/Radio", 31), ("Phone/App", 11), ("Shower/Bath", 3)));
        list.Add(S(CategoryAdultsOnly, "If you really want to see your man sweat, ask him for ___:", true,
            ("Money", 34), ("His phone", 15), ("Engagement ring", 10), ("Car/Rolls Royce", 9), ("Divorce", 7), ("Truth/Explanation", 7), ("Sex/Threesome", 5), ("A baby", 3)));
        list.Add(S(CategoryAdultsOnly, "A woman should probably not do what while she's nine months pregnant:", true,
            ("Sports/Bungee Jump", 43), ("Drink/Bar Hop", 23), ("Smoke", 7), ("Sex", 6), ("Dance/Twerk", 3), ("Fly/Travel", 3)));
        list.Add(S(CategoryTravel, "Name a US state where people say 'Y'all.'", false,
            ("Texas", 37), ("Alabama", 17), ("Georgia", 11), ("Louisiana", 7), ("Arkansas", 5), ("Tennessee", 4), ("Kentucky", 4)));
        list.Add(S(CategoryClassicTv, "Name something you try to get rid of that always comes back.", false,
            ("Last 10 lbs.", 15), ("Illness/Headache", 11), ("Zits", 8), ("Bugs/Ants", 7), ("Loser Mate/Ex", 7), ("Dust", 6), ("Weeds", 5), ("Hair/Grays", 5)));
        list.Add(S(CategoryAdultsOnly, "Name something you wish you could tell your husband, but you're afraid it will end the marriage.", true,
            ("Lame-o-Lover", 26), ("We're Broke/I Spent It", 22), ("I Cheated", 20), ("You're a Jerk", 11), ("Lose That Gut", 9), ("I Hate Your Mom", 6)));
        list.Add(S(CategoryRelationships, "If a wife is studying being a doctor, what might she practice on her husband?", false,
            ("Exam/Diagnosis", 75), ("CPR/Mouth-to-Mouth", 8), ("Shot/Needles", 5), ("Stitches", 3), ("Convo/Bad News", 3), ("Surgery/Amputate", 2), ("Bandaging", 2)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: Girl ____.", false,
            ("Girl Power", 43), ("Girl Talk", 23), ("Girlfriend", 10), ("Girlboss", 3), ("'Girl, Bye!'", 3)));
        list.Add(S(CategoryClassicTv, "Having big lips is an advantage when you're doing what?", false,
            ("Kissing", 57), ("Eat/Drinking", 17), ("Trumpet/Horn", 8), ("Pouting/Smiling", 3), ("Bobbing for Apples", 3), ("Applying Lipstick", 3)));
        list.Add(S(CategoryWork, "Name an L-word you might call your boss behind his back.", false,
            ("Loser", 65), ("Lame", 8), ("Lazy", 8), ("Liar", 6), ("Loud", 2), ("Love/Lover", 2)));
        list.Add(S(CategoryTravel, "Name a US state that's part of New England.", false,
            ("Maine", 48), ("Massachusetts", 33), ("Vermont", 7), ("Connecticut", 7)));
        list.Add(S(CategoryAdultsOnly, "Name a time when you tell your partner to be quiet.", true,
            ("Movie/TV Time", 49), ("Church", 12), ("Nap/Bedtime", 11), ("Sexy Time", 7), ("All. Day. Long.", 3)));
        list.Add(S(CategoryPopCulture, "Name something that causes people to change seats at the movies.", false,
            ("Want better view", 41), ("Noisy neighbors", 30), ("Tall person in front", 18), ("Dirty/sticky seat", 6), ("Affectionate couple", 4)));
        list.Add(S(CategoryKids, "Name something kids are taught about Abe Lincoln.", false,
            ("16th President", 56), ("Honest", 23), ("Tall", 7), ("Abolitionist", 6), ("Beard", 5)));
        list.Add(S(CategoryFood, "What do people eat in the hospital?", false,
            ("Jell-O", 46), ("Soup", 28), ("Ice cream", 12), ("Pudding", 8), ("Apple sauce", 6)));
        list.Add(S(CategoryClassicTv, "Which North Pole resident is most likely to become jealous of Santa's power?", false,
            ("Elf", 45), ("Jack Frost", 31), ("Rudolph", 14), ("Mrs. Claus", 8)));
        list.Add(S(CategoryClassicTv, "Where do you like to go barefoot?", false,
            ("Beach", 43), ("Park", 30), ("Shower", 16), ("Bed", 8)));
        list.Add(S(CategoryTravel, "Name a US city with very aggressive drivers.", false,
            ("New York", 54), ("Los Angeles", 22), ("Chicago", 19), ("Boston", 3)));
        list.Add(S(CategoryClassicTv, "Name a public place where it is ok to yell.", false,
            ("Park", 46), ("Concert", 19), ("Sports event", 17), ("Amusement park", 5)));
        list.Add(S(CategoryClassicTv, "Name a crime that some people probably commit every day.", false,
            ("Speeding", 62), ("Jaywalking", 18), ("Littering", 18)));
        list.Add(S(CategoryAdultsOnly, "Name a game that would be inappropriate at a company party.", true,
            ("Spin the Bottle", 41), ("Strip poker", 32), ("Twister", 11), ("Truth or dare", 11), ("Beer pong", 3)));
        list.Add(S(CategoryTravel, "Name something tourists point up at.", false,
            ("Tall buildings", 68), ("Statues/monuments", 14), ("Mountains", 6)));
        list.Add(S(CategoryAdultsOnly, "If a football player loses his cup, what might he put down his pants instead?", true,
            ("Socks", 21), ("Towel", 13), ("His hand", 11), ("Shoulder/knee pad", 10), ("Bowl", 7), ("Padded bra", 5), ("Toilet paper", 5), ("Coconut/shell", 4)));
        list.Add(S(CategoryFood, "If a wedding took place in a deli, what might the guests throw instead of rice?", false,
            ("Bread/bagels", 27), ("Meat/ham", 25), ("Cheese", 15), ("Seeds/rye/poppy", 13), ("Lettuce", 9), ("Pasta", 9)));
        list.Add(S(CategoryPopCulture, "Name something that follows the word 'shark.'", false,
            ("Tank", 35), ("Attack", 31), ("Bait", 23), ("Tale/tail", 4), ("Week", 4)));
        list.Add(S(CategoryPopCulture, "A song might be a hit. Name something else that might be a hit.", false,
            ("Movie", 44), ("TV show", 21), ("Play", 9), ("Dance", 9), ("Book", 8), ("Baseball/sport", 6)));
        list.Add(S(CategoryClassicTv, "Name something you don't want people to ask you for.", false,
            ("Money/donations", 91), ("Age", 3), ("Weight", 2), ("Advice", 2)));
        list.Add(S(CategoryKids, "Name a kind of dog you'd be surprised to see a chihuahua pick a fight with.", false,
            ("Pit bull", 42), ("Great Dane", 20), ("German Shepherd", 14), ("Doberman", 7), ("Rottweiler", 7), ("Saint Bernard", 7)));
        list.Add(S(CategoryClassicTv, "Tell me someone who might use the phrase 'Put your hands in the air.'", false,
            ("Cop", 63), ("Rapper/singer/DJ", 23), ("Robber", 9), ("Gym instructor", 3)));
        list.Add(S(CategoryFood, "Name something that some people refrigerate and some people don't.", false,
            ("Ketchup", 40), ("Bread", 25), ("Fruit", 19), ("Peanut butter", 14)));
        list.Add(S(CategoryKids, "Name something a pig might be asking for when it says 'oink oink.'", false,
            ("Food", 87), ("Drink/water", 8), ("Love", 2), ("Bath", 2)));
        list.Add(S(CategoryWork, "Name an occupation in which you trust a woman more than a man.", false,
            ("Nurse", 20), ("Doctor/Dentist", 19), ("Beautician/Hair", 9), ("Nanny/Day care", 7), ("Teacher", 6), ("Politician", 5), ("Massage therapist", 4)));
        list.Add(S(CategoryWork, "Name a famous man whose money is a 10 but whose looks are barely a 5.", false,
            ("Elon Musk", 25), ("Donald Trump", 25), ("Bill Gates", 17), ("Jeff Bezos", 4), ("Mark Zuckerberg", 3), ("Steve Harvey", 3)));
        list.Add(S(CategoryAdultsOnly, "Name a house you never want to be in.", true,
            ("Haunted House", 27), ("Jail/Big House", 11), ("Doghouse", 8), ("Drug House", 7), ("Small House", 7), ("Glass House", 6), ("Cat House", 5), ("Outhouse", 5)));
        list.Add(S(CategoryFunny, "When you enter a bathroom, what color do you really hope NOT to see in the toilet bowl?", false,
            ("Brown", 61), ("Yellow", 11), ("Red", 10), ("Green", 10), ("Black", 2), ("Pink", 1)));
        list.Add(S(CategoryAdultsOnly, "I'm getting really tired of my wife's ____.", true,
            ("Nagging/voice", 32), ("Cooking", 17), ("Attitude", 17), ("Spending", 13), ("Family", 5), ("Snoring", 5), ("No sex policy", 4)));
        list.Add(S(CategoryFood, "Name something you find in a breakfast buffet.", false,
            ("Eggs", 25), ("Bacon", 24), ("Sausage", 19), ("Potatoes/Hash Browns", 12), ("Juice", 7), ("Coffee", 6), ("Melon", 2), ("Cereal", 2)));
        list.Add(S(CategorySports, "Name a professional sport where the players make a lot of money.", false,
            ("Football", 29), ("Baseball", 27), ("Basketball", 24), ("Soccer", 7), ("Tennis", 7), ("Darts", 2)));
        list.Add(S(CategoryRelationships, "If there was a store that only sold husbands, most people would try to buy one with a what?", false,
            ("Job", 24), ("Personality/Humor", 15), ("Warranty/Guarantee", 14), ("Heart/Character", 12), ("Bank account", 10), ("Body/Butt", 9), ("Head of hair", 3), ("Brain", 2)));
        list.Add(S(CategoryFunny, "Name something you'd do if the person sitting next to you on an airplane had body odor.", false,
            ("Change seats", 39), ("Cover nose/Wear a mask", 24), ("Turn head", 6), ("Endure/Enjoy it", 6), ("Spray perfume", 6), ("'You reek, yo'", 3), ("Sleep", 3), ("Hang out in the bathroom", 3)));
        list.Add(S(CategoryFunny, "Name something a funeral director would hate to discover about the body they're about to bury.", false,
            ("That it's alive", 60), ("That it's the wrong person", 18), ("That it reeks", 6), ("That it's missing", 5), ("That it has something contagious", 3)));
        list.Add(S(CategoryAdultsOnly, "If you live to be 100, what do you think you'll be doing on Saturday night?", true,
            ("Sleeping", 37), ("Watching TV", 28), ("Having sex", 5), ("Dancing", 4), ("Drinking", 4), ("Eating", 3), ("Gambling", 3)));
        list.Add(S(CategoryClassicTv, "Name something that might be a day old.", false,
            ("Food", 71), ("A baby", 16), ("Animal/insect", 8), ("News", 3)));
        list.Add(S(CategoryRelationships, "Name something a wife turns on just to annoy her husband.", false,
            ("TV", 50), ("Radio", 23), ("Vacuum", 13), ("The lights", 4)));
        list.Add(S(CategorySports, "Name something that thrill seekers love to ride on.", false,
            ("Rollercoaster", 77), ("Motorcycle", 8), ("Hang glider", 3), ("Zip line", 3)));
        list.Add(S(CategoryClassicTv, "Name something people try to squeeze into.", false,
            ("Tight clothes/shoes", 84), ("Parking spot", 3), ("Crowded bus", 2), ("Dining booth", 2)));
        list.Add(S(CategoryAdultsOnly, "Name a question that mothers love to ask their grown sons.", true,
            ("Met Ms./Mr. Right?", 36), ("Having kids?", 20), ("Eating enough?", 15), ("Love/miss me?", 6), ("How are you?", 6), ("Are you making money?", 4), ("Are you cleaning?", 4), ("Are you having sex?", 4)));
        list.Add(S(CategoryClassicTv, "Name something you shouldn't be holding while you're driving.", false,
            ("Phone", 59), ("Food or drink", 12), ("Alcoholic beverage", 12), ("Crying baby", 11), ("Cigarette", 2), ("Murder weapon", 2)));
        list.Add(S(CategoryClassicTv, "Name a musical instrument people strum.", false,
            ("Guitar", 69), ("Banjo", 21), ("Ukulele", 4), ("Harp", 2)));
        list.Add(S(CategoryWork, "Name a profession that involves getting wet.", false,
            ("Diver/swimmer", 50), ("Lifeguard", 27), ("Firefighter", 9), ("Plumber", 5)));
        list.Add(S(CategoryClassicTv, "Name a place that always has a long bathroom line.", false,
            ("Sports venue", 28), ("Concert", 27), ("Bar/club", 15), ("Movie", 8), ("Theme park/fair", 6), ("Restaurant", 5), ("Every ladies' room", 4)));
        list.Add(S(CategoryClassicTv, "What is a common fear that many people have?", false,
            ("Heights", 50), ("Spiders", 25), ("Public speaking", 15), ("Flying", 10)));
        list.Add(S(CategoryEveryday, "What is a common item people forget to take with them when leaving the house?", false,
            ("Keys", 50), ("Phone", 25), ("Wallet", 15), ("Sunglasses", 10)));
        list.Add(S(CategoryEveryday, "Name a household chore that nobody likes to do.", false,
            ("Cleaning the bathroom", 45), ("Washing dishes", 25), ("Vacuuming", 20), ("Doing laundry", 10)));
        list.Add(S(CategoryClassicTv, "Name something people do when they are bored.", false,
            ("Watch TV", 40), ("Play video games", 30), ("Read a book", 15), ("Take a nap", 15)));
        list.Add(S(CategoryPopCulture, "Name something associated with vampires.", false,
            ("Twilight", 33), ("Blood/Bloodsucker", 29), ("Garlic", 9), ("Bat", 7), ("Cape", 7), ("Dracula", 5), ("Fangs", 4), ("Halloween", 4)));
        list.Add(S(CategoryFood, "Name something in a bakery a baker might call his wife.", false,
            ("Honey/Buns", 32), ("His Oven", 9), ("Sweet/Sweetie", 9), ("Cupcake", 8), ("Muffin", 7), ("Sugar", 5), ("Donut", 5), ("Doughy", 4)));
        list.Add(S(CategoryClassicTv, "Name something in a person's closet that only comes out on special occasions.", false,
            ("Suit/Tux", 35), ("Dress", 26), ("Jewelry", 10), ("Dress Shoes", 6), ("Shotgun", 4)));
        list.Add(S(CategorySports, "Name something you might see a commercial for during a baseball game.", false,
            ("Car/Truck", 28), ("Baseball Equipment/Jerseys", 26), ("Baseball Games/Tickets", 25), ("Restaurants", 9), ("Medication", 6), ("Beer", 4)));
        list.Add(S(CategoryFunny, "If your dog ran away, name something you'd be surprised he took with him.", false,
            ("The Cat", 23), ("Leash/Collar", 17), ("Food/Bowl", 16), ("His Bone", 9), ("Clothes/Shoe", 6), ("Bed/Pillow", 6), ("Favorite Toy", 4), ("Wallet/Money", 4)));
        list.Add(S(CategoryKids, "Name an occasion where parents force their kids to wear a certain outfit.", false,
            ("Wedding", 26), ("Easter", 23), ("Halloween", 20), ("Church", 15), ("Christmas", 4), ("School Picture Day", 4)));
        list.Add(S(CategoryWork, "Name a reason that someone might ride their bike to work.", false,
            ("No car", 46), ("Exercise", 23), ("Save gas", 20), ("Environment", 7)));
        list.Add(S(CategoryWork, "Name qualities of a bad boss.", false,
            ("Micromanager", 29), ("Incompetent", 24), ("Angry", 20), ("Irresponsible", 14), ("Oblivious", 13)));
        list.Add(S(CategoryFood, "Name a food dogs love just as much as humans do.", false,
            ("Steak", 48), ("Chicken", 14), ("Bread", 13), ("Hamburger", 13), ("Cheese", 8)));
        list.Add(S(CategoryClassicTv, "Name something that shakes, rattles, and rolls.", false,
            ("An Old Car", 31), ("A Rattle/Toy", 29), ("A Rattlesnake", 15), ("Music/Singers", 8), ("Dancing Bod/Booty", 4), ("Dice", 4)));
        list.Add(S(CategoryClassicTv, "Other than feet, name something that runs.", false,
            ("Water/Toilet", 37), ("Engine/Car", 24), ("Refrigerator", 10), ("Nose", 8), ("Pantyhose", 8), ("Clock", 3)));
        list.Add(S(CategoryAdultsOnly, "Name a word that rhymes with 'election.'", true,
            ("Selection", 32), ("Erection", 23), ("Perfection", 6), ("Detection", 6), ("Protection", 5), ("Rejection", 4), ("Collection", 4), ("Section", 4)));
        list.Add(S(CategoryClassicTv, "Name something with teeth.", false,
            ("Animals", 66), ("People", 19), ("A Comb", 8), ("A Zipper", 4), ("A Saw", 2)));
        list.Add(S(CategoryPopCulture, "Name something you would ask the Wizard for in the Land of Oz.", false,
            ("Money", 37), ("Health/A New Heart", 17), ("A Brain", 7), ("Hot Bod", 5), ("Peace on Earth", 4), ("Love", 4), ("Happiness", 4), ("Magic Power/To Fly", 4)));
        list.Add(S(CategoryEveryday, "Name something people might only do once a week.", false,
            ("Laundry", 27), ("Grocery shop", 25), ("Exercise", 21), ("Go to church", 15), ("Mow the yard", 12)));
        list.Add(S(CategoryAdultsOnly, "Name something a husband might find all over the bed that makes him suspect his wife is having an affair with a baker.", true,
            ("Flour", 70), ("Baked goods/crumbs", 10), ("Sugar", 10), ("Icing/frosting", 5), ("Dough", 2), ("Yeast", 2)));
        list.Add(S(CategoryAdultsOnly, "Name another word people say for 'rear end.'", true,
            ("Butt/Buttocks", 54), ("Arse", 18), ("Backside", 6), ("Derriere", 4), ("Bottom", 3), ("Heine", 3)));
        list.Add(S(CategoryWork, "Name something people deliver for a living.", false,
            ("Mail", 28), ("Newspapers", 33), ("Pizza", 20), ("Flowers", 6), ("Packages", 3), ("Furniture", 2), ("Babies", 2)));
        list.Add(S(CategoryEveryday, "Name something you'd do in front of a mirror.", false,
            ("Brush teeth", 26), ("Brush hair", 23), ("Pop a pimple/zit", 19), ("Check your outfit", 17), ("Practice dance moves", 15)));
        list.Add(S(CategoryClassicTv, "Name something people tend to fall out of.", false,
            ("Tree", 36), ("Love", 25), ("Bed", 21), ("Chair", 12), ("Car", 6)));
        list.Add(S(CategorySports, "Name a reason to celebrate a party.", false,
            ("Graduation", 32), ("Wedding", 26), ("Holiday Party", 20), ("Bar Mitzvah", 14), ("Bachelor/Bachelorette", 8)));
        list.Add(S(CategoryAdultsOnly, "What's the most fun thing to do with another woman?", true,
            ("Shop", 46), ("Yak/gossip", 31), ("Dine out", 6), ("Drink cocktails", 5), ("Laugh", 4), ("Make out", 3)));
        list.Add(S(CategoryFood, "Name something you might eat with crackers.", false,
            ("Soup", 28), ("Cheese", 24), ("Peanut Butter", 21), ("Chili", 16), ("Sliced meats", 11)));
        list.Add(S(CategoryEveryday, "Name something you might do at night.", false,
            ("Read a book", 26), ("Play on your phone", 23), ("Play a board game", 20), ("Play a videogame", 17), ("Meditate", 14)));
        list.Add(S(CategoryClassicTv, "Name hot things.", false,
            ("Fire", 26), ("Coffee", 24), ("Tea", 21), ("Stove", 16), ("Fireplace", 13)));
        list.Add(S(CategoryFunny, "If a man ran out of deodorant, name a fruit he might rub under his pits to hide the odor.", false,
            ("Orange", 38), ("Lemon", 35), ("Apple", 7), ("Pineapple", 7), ("Banana", 3), ("Strawberry", 2), ("Lime", 2)));
        list.Add(S(CategoryClassicTv, "Name a gift to surprise a person you know.", false,
            ("New car", 30), ("Clothes", 25), ("Gift card", 20), ("Money", 14), ("Jewelry", 11)));
        list.Add(S(CategoryPopCulture, "Name things you would post on social media.", false,
            ("Selfie", 31), ("Vacation pictures", 24), ("Pictures of friends", 19), ("Your meal", 15), ("Your coffee", 11)));
        list.Add(S(CategoryKids, "Name an animal that starts with the letter 'E.'", false,
            ("Elephant", 85), ("Eagle", 7), ("Eel", 3), ("Emu", 3)));
        list.Add(S(CategoryRelationships, "Give me one word you'd use to describe the last kiss your man gave you.", false,
            ("Warm", 27), ("Sloppy", 25), ("Wet", 21), ("Quick", 14), ("Sweet", 5), ("Perfect", 4), ("Happy", 2)));
        list.Add(S(CategoryKids, "Name a word that rhymes with 'teeny.'", false,
            ("Weenie", 71), ("Beanie", 15), ("Meanie", 12), ("Genie", 2)));
        list.Add(S(CategoryKids, "Name something you do that rhymes with 'grow up.'", false,
            ("Throw up", 74), ("Show up", 16), ("Blow up", 8), ("Slow up", 2)));
        list.Add(S(CategoryRelationships, "Name something that's easier to catch than catching a man.", false,
            ("Cold/flu", 58), ("Fish", 26), ("Bus", 11), ("Frisbee", 3)));
        list.Add(S(CategoryFunny, "Name something that might come out of your nose when you laugh.", false,
            ("Snot", 48), ("Milk", 32), ("Water", 5), ("Soda", 4), ("Breath", 3)));
        list.Add(S(CategoryKids, "Name something to which a lot of kids seem almost addicted.", false,
            ("Computer/games", 41), ("Candy/junk food", 29), ("Television", 20), ("Music", 5)));
        list.Add(S(CategoryFunny, "Name something people ride that causes them to throw up.", false,
            ("Roller coaster", 56), ("Boat/ship", 13), ("Car", 10), ("Ferris wheel", 9)));
        list.Add(S(CategoryRelationships, "Fill in the blank: I did everything for my guy and I never got a ____.", false,
            ("Thank-you", 74), ("Nickel/dime", 10), ("Ring/diamond", 9), ("Kiss", 4)));
        list.Add(S(CategoryFood, "Name a soda that people like to drink.", false,
            ("Coca Cola", 39), ("Diet Coke", 29), ("Pepsi", 14), ("Dr. Pepper", 11), ("Mountain Dew", 7)));
        list.Add(S(CategoryClassicTv, "Name something that drips.", false,
            ("Water/faucet", 92), ("A nose", 4), ("A candle", 2), ("Coffee", 2)));
        list.Add(S(CategoryKids, "Name something kids just love to jump on.", false,
            ("Bed", 71), ("Trampoline", 20), ("Couch", 5), ("Pile of leaves", 3)));
        list.Add(S(CategoryAdultsOnly, "Name an occasion for which you might wear lucky underwear.", true,
            ("Hot Date", 30), ("Job Interview", 16), ("Casino/Gambling", 11), ("Sporting Event", 9), ("Wedding/Night", 7), ("Anniversary", 5), ("Valentine's Day", 4), ("Exam/Finals", 4)));
        list.Add(S(CategoryRelationships, "Name something you'd do if your date took you to Chuck E. Cheese.", false,
            ("Play games", 29), ("Leave/walk out", 28), ("Eat lots of pizza", 15), ("Dump him", 15), ("Laugh", 12)));
        list.Add(S(CategoryEveryday, "Name a place where people tend to lose their keys.", false,
            ("Home", 55), ("Shopping mall", 17), ("Purse", 10), ("Car", 7), ("Bar", 6), ("Beach", 5)));
        list.Add(S(CategorySports, "Name something a cowboy might ride if he lost his horse.", false,
            ("Donkey/mule", 42), ("Bull/cow", 31), ("Motorcycle", 11), ("Truck/car", 8), ("Train", 4), ("Another horse", 2)));
        list.Add(S(CategoryWork, "Name ways to get rich quickly.", false,
            ("Invest", 28), ("Save money", 24), ("Buy bitcoin", 20), ("Gamble", 15), ("Get a job", 13)));
        list.Add(S(CategoryFood, "Name a food that is commonly deep-fried.", false,
            ("Chicken", 61), ("Potatoes/fries", 23), ("Seafood", 11), ("Eggplant", 2)));
        list.Add(S(CategoryWork, "Name a reason people might give for running late to work.", false,
            ("Overslept", 52), ("Traffic", 25), ("Car problems", 17), ("Illness", 6)));
        list.Add(S(CategoryTravel, "Name the worst thing to forget to pack when you go on vacation.", false,
            ("Toiletries", 29), ("Clothes/shoes", 28), ("Money/credit card", 20), ("Medication", 9), ("Camera", 6)));
        list.Add(S(CategoryClassicTv, "Name something that gets pumped up.", false,
            ("Tire", 48), ("Balloon", 13), ("Ball", 10), ("Muscles", 8)));
        list.Add(S(CategoryKids, "Name a word that rhymes with 'will' that's associated with doctors.", false,
            ("Bill", 63), ("Pill", 22), ("Kill", 10), ("Chill", 3), ("Ill", 2)));
        list.Add(S(CategoryClassicTv, "Name a place that's filled with people who don't want to be there.", false,
            ("Jail/prison", 36), ("Hell", 10), ("Work/meetings", 10), ("Cemetery", 8), ("Church", 8)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: You're in deep ____.", false,
            ("Doo-doo", 53), ("Trouble", 22), ("Water", 21), ("Sleep", 4)));
        list.Add(S(CategoryEveryday, "Name something specific you make sure to clean before company comes over.", false,
            ("Bathroom", 59), ("Kitchen", 18), ("Carpet/floor", 11), ("Living room", 3), ("Myself", 3)));
        list.Add(S(CategoryPopCulture, "Name a movie monster you think could take Dracula in a fight.", false,
            ("Godzilla", 43), ("Frankenstein", 26), ("King Kong", 13), ("Wolfman/werewolf", 10), ("Freddy Krueger", 5), ("Jason", 2)));
        list.Add(S(CategoryWork, "Name an office supply you'd use to pick food out of your teeth.", false,
            ("Paper clip", 53), ("Paper/envelope", 12), ("Pen/pencil", 9), ("Staple", 9), ("Letter opener", 8), ("Tack/pin", 6)));
        list.Add(S(CategoryFood, "Name something in your refrigerator that you should thank a cow for.", false,
            ("Milk", 68), ("Cheese", 19), ("Steak/hamburger", 8), ("Butter", 4)));
        list.Add(S(CategoryClassicTv, "Name something people say is on the house.", false,
            ("Drink", 88), ("Dessert/meal", 3), ("Address", 2), ("Chimney", 2), ("Roof", 2)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: Hold the ____.", false,
            ("Phone", 26), ("Door", 14), ("Mayo", 10), ("Elevator", 9), ("Line", 6)));
        list.Add(S(CategorySports, "Name your favorite thing to do at parties.", false,
            ("Dance", 45), ("Socialize/talk", 21), ("Drink", 18), ("Eat", 8), ("Sing/karaoke", 6)));
        list.Add(S(CategoryAdultsOnly, "Fill in the blank: In the bedroom, my husband's superhero name would be ____ Man.", true,
            ("Iron Man", 25), ("Superman", 24), ("Minuteman", 14), ("Macho Man", 11), ("Batman", 11), ("Spider-Man", 2)));
        list.Add(S(CategoryClassicTv, "Name something that might be referred to as a dead end.", false,
            ("A street/road", 47), ("A job", 28), ("A relationship", 14), ("An argument", 5), ("A lead/info", 2), ("Hair", 2)));
        list.Add(S(CategoryPopCulture, "If Batman went broke, he just might have to sell his Bat-what?", false,
            ("Batmobile", 81), ("Batcave", 9), ("Batcopter", 2), ("Batcycle", 2), ("Batplane", 2)));
        list.Add(S(CategoryKids, "Name someplace a teenager complains about having to go.", false,
            ("School/college", 56), ("Church", 26), ("Family function", 9), ("Dentist/doctor", 4), ("Grocery store", 2), ("Work", 2)));
        list.Add(S(CategoryFood, "Name a way eggs are prepared that could also describe a person.", false,
            ("Scrambled", 53), ("Hard-boiled", 13), ("Over easy", 12), ("Fried", 11), ("Sunny-side up", 7), ("Eggs Benedict", 2)));
        list.Add(S(CategoryRelationships, "What's something that can turn an ordinary bath into a romantic one?", false,
            ("Candles", 39), ("Bubbles", 34), ("Rose petals", 9), ("Another person", 7), ("Music", 3), ("Alcohol", 3), ("Bath oil", 3)));
        list.Add(S(CategoryTravel, "Name something that some people are afraid to ride on or in.", false,
            ("Airplane", 44), ("Motorcycle", 21), ("Roller coaster", 16), ("Boat", 4), ("Horse", 4), ("Elevator", 3)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: Tongue ______.", false,
            ("Tongue-tied", 33), ("Tongue-in-cheek", 23), ("Tongue twister", 10), ("Tongue lashing", 8), ("Tongue depressor", 7), ("Tongue kiss", 4)));
        list.Add(S(CategoryClassicTv, "Name something that has the word 'super' in it.", false,
            ("Superman", 47), ("Super Bowl", 9), ("Supermarket", 9), ("Super glue", 6), ("Superintendent", 6), ("Supersize", 5), ("Superstar", 5)));
        list.Add(S(CategoryAdultsOnly, "Fill in the blank: Lady _____.", true,
            ("Lady Gaga", 27), ("Lady Luck", 24), ("Lady Godiva", 18), ("Ladybug", 13), ("Lady-killer", 4), ("Lady parts", 3)));
        list.Add(S(CategoryClassicTv, "Name something that comes in packs of six or 12.", false,
            ("Soda", 36), ("Beer", 35), ("Eggs", 9), ("Hot dogs", 4), ("Donuts", 3), ("Gum", 3), ("Toilet tissue", 3)));
        list.Add(S(CategoryWork, "Name a US city where lots of rich people live.", false,
            ("LA/Beverly Hills", 48), ("New York", 21), ("Miami", 9), ("Las Vegas", 8), ("Palm Beach", 4), ("Philadelphia", 4), ("San Francisco", 4)));
        list.Add(S(CategoryAdultsOnly, "Name a way your man is like a good cut of meat.", true,
            ("Lean", 24), ("Tender", 19), ("Beefy", 11), ("Juicy", 10), ("Prime", 7), ("Rare", 6), ("Well-done", 5)));
        list.Add(S(CategoryFunny, "After you murder someone, name something specific you must quickly get rid of.", false,
            ("The weapon", 58), ("The body", 27), ("Blood", 6), ("Fingerprints", 5), ("My clothes/shoes", 4)));
        list.Add(S(CategoryFunny, "Fill in the blank: Having a bird poop on you is bad, but imagine how much worse it would be if ______ could fly.", false,
            ("Elephants", 29), ("Cows", 22), ("Pigs", 21), ("Horses", 12), ("Dogs", 7), ("Humans", 3), ("Rats", 2)));
        list.Add(S(CategoryClassicTv, "If you ran your fingers through a man's hair, what would you hate to find in it?", false,
            ("Lice/bugs", 45), ("Dandruff", 13), ("Dirt", 13), ("Oil/grease", 9), ("Gel", 6), ("Extensions", 3), ("Food", 2)));
        list.Add(S(CategoryClassicTv, "Name a kind of ball it might feel like a woman is pushing out when she gives birth.", false,
            ("Basketball", 49), ("Bowling ball", 17), ("Football", 8), ("Beach ball", 7), ("Soccer ball", 6), ("Medicine ball", 4), ("Softball", 2)));
        list.Add(S(CategorySports, "Name an animal that's easy to imitate in charades.", false,
            ("Monkey/ape", 32), ("Dog", 21), ("Cat", 16), ("Bird", 14), ("Elephant", 4), ("Kangaroo", 4), ("Rabbit", 4)));
        list.Add(S(CategorySports, "Name a kind of hoop.", false,
            ("Hula-Hoop", 74), ("Basketball hoop", 18), ("Earring hoop", 4), ("Embroidery hoop", 3)));
        list.Add(S(CategoryRelationships, "Tell me something you have that has lasted longer than most of your relationships.", false,
            ("Shoes/clothes", 17), ("Jewelry/watch", 13), ("House", 10), ("Car", 9), ("Friendships", 8), ("Pet", 8), ("Children", 5), ("Job", 4)));
        list.Add(S(CategoryAdultsOnly, "Fill in the blank: My man is a love ____.", true,
            ("Machine", 42), ("Bug", 14), ("Muffin", 10), ("Addict", 10), ("Hound", 8), ("Magnet", 4), ("Boat", 3)));
        list.Add(S(CategoryTravel, "What US state do you think has the most beautiful women?", false,
            ("California", 53), ("Florida", 15), ("Hawaii", 12), ("New York", 9), ("Indiana", 2), ("New Jersey", 2), ("Texas", 2), ("Georgia", 2)));
        list.Add(S(CategoryFood, "Name something that's cheap and greasy.", false,
            ("Burger", 36), ("French fries", 32), ("Chicken/wings", 7), ("Oil/grease/lard", 7), ("Pizza", 5), ("Bacon", 4), ("My ex", 2), ("Taco", 2)));
        list.Add(S(CategoryFunny, "Tell me something of yours that you swear is possessed.", false,
            ("Children", 16), ("Car", 14), ("House", 10), ("Pet", 10), ("Computer", 9), ("Myself", 8), ("Cellphone", 5), ("Spouse", 4)));
        list.Add(S(CategoryRelationships, "Tell me a country where you think the men are sexier than American men.", false,
            ("Italy", 35), ("France", 15), ("Australia", 12), ("England", 6), ("Spain", 6), ("Brazil", 4), ("Ireland", 4), ("Norway", 4)));
        list.Add(S(CategoryKids, "Name a word a dog understands.", false,
            ("Sit", 54), ("Come", 11), ("Walk", 6), ("Food", 6), ("Their name", 5), ("Stay", 4), ("Fetch", 3), ("Treat", 2)));
        list.Add(S(CategoryClassicTv, "Give me a phrase that starts with the words, 'Off the...'", false,
            ("Off the wall", 34), ("Off the hook", 29), ("Off the cuff", 10), ("Off the record", 7), ("Off the chart", 6), ("Off the deep end", 2), ("Off the rack", 2), ("Off the top of your head", 2)));
        list.Add(S(CategoryClassicTv, "Name something you stuff just as full as you can get it.", false,
            ("Turkey", 39), ("Trash cans", 14), ("Christmas stocking", 6), ("Suitcase", 6), ("Pillow", 6), ("Teddy bear", 5), ("Purse", 5), ("Stomach", 4)));
        list.Add(S(CategoryKids, "Give me a word that rhymes with 'hustle.'", false,
            ("Bustle", 73), ("Muscle", 15), ("Rustle", 9), ("Tussle", 3)));
        list.Add(S(CategoryAdultsOnly, "If a man speaks seven languages, which one would he use when he wants to sound sexy?", true,
            ("French", 60), ("Italian", 23), ("English/Cockney", 8), ("Spanish", 3), ("Body language", 2)));
        list.Add(S(CategoryClassicTv, "Name a good musical instrument for someone who is full of hot air.", false,
            ("Tuba", 56), ("Trumpet", 17), ("Trombone", 8), ("Bagpipes", 8), ("Saxophone", 5), ("Flute", 4)));
        list.Add(S(CategoryRelationships, "You know a guy is really into you if he kisses your what?", false,
            ("Forehead/head", 30), ("Cheek", 22), ("Neck", 15), ("Lips", 14), ("Hand", 11), ("Ears", 7)));
        list.Add(S(CategoryKids, "Name an animal that doesn't have a leg to stand on.", false,
            ("Snake", 59), ("Fish/shark/eel", 23), ("Whale", 5), ("Seal/sea lion", 4), ("Dolphin/porpoise", 3), ("Snail/slug", 3), ("Worm", 2)));
        list.Add(S(CategoryFunny, "Name an animal that might like to watch the DVD 'Squirrels Gone Wild'.", false,
            ("Dog", 39), ("Cat", 21), ("Squirrel", 21), ("Chipmunk", 8), ("Coyote", 3), ("Bird/eagle", 3), ("Rabbit", 2)));
        list.Add(S(CategoryWork, "Name a place you stop going to when you're broke.", false,
            ("Restaurants", 32), ("Store/mall", 16), ("Bar/nightclub", 16), ("Casino", 15), ("The movies", 8), ("The bank", 4), ("Racetrack", 3), ("Ball game", 2)));
        list.Add(S(CategoryAdultsOnly, "Name the first thing Steve Harvey would remove if he were in a game of strip poker.", true,
            ("His tie", 42), ("His shoes", 15), ("His shirt", 14), ("His jacket", 9), ("His hat", 6), ("His mustache", 4), ("His watch", 3), ("His pants", 2)));
        list.Add(S(CategoryRelationships, "Name something a mother might pick out for her adult son.", false,
            ("Clothes", 79), ("A woman/wife", 9), ("Furniture", 3), ("Groceries/food", 2)));
        list.Add(S(CategoryPopCulture, "If they made a Judge Judy doll, name something it might come with.", false,
            ("Gavel/mallet", 64), ("Big mouth/attitude", 15), ("Robe/gown", 14), ("Glasses", 2)));
        list.Add(S(CategoryClassicTv, "Name something that parents can't wait for their children to get out of.", false,
            ("The house", 36), ("Diapers", 35), ("School/college", 21), ("Teens/puberty", 4)));
        list.Add(S(CategoryAdultsOnly, "In one word, describe the underwear your man is wearing right now.", true,
            ("Boxers", 31), ("Tighty-whities", 23), ("Briefs", 19), ("None", 6), ("Torn", 5), ("Ugly", 5), ("Sexy", 3), ("Boring", 3)));
        list.Add(S(CategoryFunny, "Name a place you'd hate to find toenail clippings.", false,
            ("My food/plate", 48), ("My bed", 36), ("On floor/in rug", 6), ("Table/counter", 5), ("On couch", 2)));
        list.Add(S(CategorySports, "Name an American city where they know how to party hard.", false,
            ("New Orleans", 31), ("New York", 21), ("Las Vegas", 19), ("Los Angeles", 10), ("Miami", 4), ("Chicago", 4)));
        list.Add(S(CategoryAdultsOnly, "Name something you associate with camels.", true,
            ("Hump", 71), ("Desert", 13), ("Cigarettes", 5), ("Toe/foot", 3), ("Water", 3), ("Smell/bad breath", 2)));
        list.Add(S(CategoryPopCulture, "If Steve Harvey were your neighbor, name something of his you might ask to borrow.", false,
            ("Car", 24), ("Suits/clothes", 19), ("$15 million", 17), ("Jokes/humor", 7), ("Mower/lawn service", 5), ("Sugar", 5)));
        list.Add(S(CategoryClassicTv, "Name a place you'd hate to spend even one night.", false,
            ("In-laws' home", 20), ("Jail/prison", 19), ("Hospital", 12), ("Office/work", 8), ("On the couch", 7), ("Campground", 7)));
        list.Add(S(CategoryClassicTv, "Name something you'd hate to have happen while you're taking a bath.", false,
            ("Phone rings", 35), ("No hot water", 24), ("Doorbell rings", 8), ("Get electrocuted", 6), ("Power outage", 4), ("Slip/fall", 4), ("Someone comes in", 4)));
        list.Add(S(CategoryRelationships, "Name something of your wife's you like to wear because it's so soft.", false,
            ("Her robe", 33), ("Her pajamas", 16), ("Her sweater", 15), ("Her slippers", 11), ("Her T-shirt", 9), ("Her coat", 5), ("Her nightie", 3), ("Her scarf", 3)));

        // =========================================================================
        // 12. CLASSPOINT HILARIOUS GAME-NIGHT COLLECTION (106 unique deduplicated surveys)
        // =========================================================================
        list.Add(S(CategoryFunny, "Name something snowmen might have nightmares about.", false,
            ("Sun/Beach Weather", 62), ("Fire/Flame Throwers", 14), ("Blow Dryers", 3), ("Rain", 3), ("Snowplow/Shovel", 3), ("Drought", 2), ("Snowballs", 2), ("Peeing Dogs/Pee", 2)));
        list.Add(S(CategoryAdultsOnly, "Name something that gets passed around.", true,
            ("A joint", 34), ("A cold", 23), ("A collection plate", 12), ("A rumor", 9), ("A baby", 6)));
        list.Add(S(CategoryFunny, "If your refrigerator could talk, what complaint would it have about you?", false,
            ("Too much expired food", 30), ("Opening it too often", 25), ("Not cleaning spills promptly", 20), ("Ignoring the vegetables", 15), ("Stocking it with weird leftovers", 10)));
        list.Add(S(CategoryWork, "What's the most embarrassing thing to happen during a job interview?", false,
            ("Accidentally calling the interviewer 'Mom'", 42), ("Forgetting the company's/interviewer's name", 35), ("Tripped and fell", 14), ("Wearing mismatched socks", 4)));
        list.Add(S(CategoryClassicTv, "Name something that might ripple.", false,
            ("Water/Stream", 63), ("Body/Muscles", 30), ("Potato Chips", 4), ("Pants", 3)));
        list.Add(S(CategoryClassicTv, "Name something that might be full of holes.", false,
            ("Swiss Cheese", 40), ("Clothes/Socks", 16), ("Alibi/Story", 14), ("Net/Fishing Net", 9), ("Colander/Strainer", 8), ("Golf Course", 2), ("Screen", 2), ("Road/Street", 2)));
        list.Add(S(CategoryAdultsOnly, "Name something that a doctor might pull out of a person.", true,
            ("A gerbil", 32), ("A baby", 23), ("A tumor", 15), ("A tooth", 9), ("A bullet", 7)));
        list.Add(S(CategoryClassicTv, "Name something people swap.", false,
            ("Clothes/Shoes", 23), ("Phone Numbers", 20), ("Stories/Gossip", 19), ("Spit/Germs", 14), ("Books", 11), ("Recipes", 8)));
        list.Add(S(CategoryClassicTv, "Name something you see outside that would make you want to stay inside.", false,
            ("Bad Weather/Tornado", 71), ("Bear/Animal", 13), ("Zombies", 3), ("Apocalypse", 2), ("Fire/Smoke", 2), ("Bad Celebrities", 2)));
        list.Add(S(CategoryClassicTv, "Name a reason a person might wake up at 2:00 in the morning.", false,
            ("Nature's call", 44), ("Thirsty", 25), ("Hungry", 10), ("Nightmare", 7), ("Restless", 5)));
        list.Add(S(CategoryClassicTv, "When you hear a noise coming from your basement, what do you pray that it isn't?", false,
            ("Another Person", 42), ("Ghost/Monster", 25), ("Animals/Rats", 21), ("Flood/Water Heater", 10)));
        list.Add(S(CategoryEveryday, "After finally moving the couch for the first time in ten years, name something you might find underneath it.", false,
            ("Money/Change", 52), ("Dust", 25), ("Food", 7), ("Toys", 5), ("Remote", 4), ("Clothes/Shoes", 4)));
        list.Add(S(CategoryClassicTv, "Name something people change on a regular basis.", false,
            ("Clothes", 85), ("TV Channel", 6), ("Their Minds", 4), ("Hair", 3)));
        list.Add(S(CategoryEveryday, "Name something you do to your nose.", false,
            ("Blow", 55), ("Pick", 27), ("Scratch/Rub", 9), ("Wipe", 5), ("Pierce", 2)));
        list.Add(S(CategoryClassicTv, "Name something that breaks out.", false,
            ("Face/Skin Blemish", 83), ("Convict", 11), ("Pet/Animal", 3), ("Flu/Epidemic", 2)));
        list.Add(S(CategoryClassicTv, "Like it or not, name a place people have to go.", false,
            ("Bathroom", 53), ("Work", 21), ("Hospital/Dentist", 10), ("Grocery Store", 5), ("Court/Jury Duty", 4), ("DMV", 4)));
        list.Add(S(CategoryClassicTv, "Name a place people go in the pursuit of happiness.", false,
            ("Vacation", 60), ("Church", 23), ("Bar/Night Club", 8), ("Spa", 7)));
        list.Add(S(CategoryEveryday, "Name the worst place to accidentally fall asleep.", false,
            ("Car/Behind Wheel", 60), ("Work/Meeting", 17), ("Bus/Train", 11), ("Church", 11)));
        list.Add(S(CategoryEveryday, "Name something that makes people sneeze.", false,
            ("Pepper", 52), ("Pollen", 30), ("Dust", 6), ("Ragweed", 3), ("Colds", 2)));
        list.Add(S(CategorySports, "Name something people kick.", false,
            ("Balls", 65), ("Tires", 10), ("Dogs", 8), ("Cans", 7), ("Buckets", 6)));
        list.Add(S(CategoryEveryday, "Name a reason someone might pretend to be asleep.", false,
            ("To avoid doing the dishes", 30), ("Dodging a phone call", 25), ("Escaping a conversation", 20), ("Evading household chores", 15), ("Faking it during a boring meeting", 10)));
        list.Add(S(CategoryFunny, "Name a place you would never want to hear someone say, 'Oops!'", false,
            ("Operating room", 35), ("On an airplane", 25), ("Nuclear power plant", 20), ("In a library", 10), ("During a job interview", 5)));
        list.Add(S(CategoryFunny, "Name something you wouldn't want to find in your cereal box.", false,
            ("A live insect", 30), ("A pair of socks", 25), ("A love letter from the milk carton", 20), ("A GPS tracker", 15), ("Another smaller cereal box", 10)));
        list.Add(S(CategoryFunny, "Name something people do in elevators when they think no one is watching.", false,
            ("Dance like nobody's watching", 35), ("Check themselves out in the mirror", 20), ("Practice their acceptance speech", 15), ("Have a silent staring contest with the elevator buttons", 5)));
        list.Add(S(CategoryFunny, "Name the lumpiest part of your body.", false,
            ("Belly", 44), ("Rump", 16), ("Thigh", 10), ("Chest", 6), ("Arms", 6), ("Hips", 5)));
        list.Add(S(CategoryEveryday, "Name something people do in the bathroom that they wouldn't admit to.", false,
            ("Singing loudly", 30), ("Talking to themselves", 25), ("Checking social media", 20), ("Trying out dance moves", 15), ("Reading shampoo bottle labels", 10)));
        list.Add(S(CategoryFood, "Besides the weasel, name something that goes 'pop'.", false,
            ("Popcorn", 24), ("Rice Krispies", 17), ("Balloons", 10), ("Pringles", 5), ("Bubbles", 4)));
        list.Add(S(CategoryEveryday, "Name something you might accidentally shrink in the wash.", false,
            ("Favorite sweater", 30), ("Lucky socks", 25), ("Towels", 20), ("Jeans", 15), ("Your hopes and dreams", 10)));
        list.Add(S(CategoryFunny, "Name something you'd find in a superhero's laundry basket.", false,
            ("Cape with dry cleaning tag", 30), ("Spandex costume", 25), ("Utility belt", 20), ("Mask with eye holes cut out", 15), ("Invisible socks", 10)));
        list.Add(S(CategoryClassicTv, "Name something a person might get caught in.", false,
            ("Rain", 24), ("Lie", 22), ("Trap", 10), ("Traffic", 10), ("Net", 5)));
        list.Add(S(CategoryFunny, "There is a dead body in the house. What do you do with it?", false,
            ("Bury it", 28), ("Hide it in the fridge", 18), ("Call cops anyway", 11), ("Leave it/don't touch", 10), ("Burn it", 7), ("Take to neighbor's", 7), ("Toss in lake", 5), ("Trash/dumpster", 5)));
        list.Add(S(CategoryClassicTv, "What can you have layers of?", false,
            ("Clothing", 36), ("Skin", 20), ("Cake", 17), ("Fat", 14), ("Hair", 5), ("Blanket", 3)));
        list.Add(S(CategoryWork, "Name an occupation in which you'd worry about leaks.", false,
            ("Plumber", 66), ("Politicians/Government", 16), ("Boat captain", 4), ("Gas worker", 3)));
        list.Add(S(CategoryAdultsOnly, "Name a reason that men give for going bald.", true,
            ("Stress", 31), ("Virility", 18), ("Hereditary", 14), ("Old Age", 12), ("Intelligence", 8), ("Wife", 6)));
        list.Add(S(CategoryClassicTv, "Name something you'd wish grew on trees.", false,
            ("Money", 35), ("Pizza", 25), ("Chocolate", 20), ("Clean laundry", 10), ("Wi-Fi signals", 5)));
        list.Add(S(CategoryFunny, "Name something you'd find in a pirate's junk drawer.", false,
            ("Eyepatch collection", 30), ("Map to buried treasure", 25), ("Parrot feathers", 20), ("Hook maintenance kit", 15), ("Peg leg accessories", 10)));
        list.Add(S(CategoryClassicTv, "Name something a really lazy person might get their dog to fetch for them.", false,
            ("Paper", 48), ("Slippers", 26), ("Remote", 11), ("Beer", 7), ("Shoes", 5)));
        list.Add(S(CategoryClassicTv, "Name a place in the newspaper you wouldn't want to see your name.", false,
            ("Obituary", 75), ("Wanted list", 10), ("Front page", 9), ("Personals", 3)));
        list.Add(S(CategoryClassicTv, "Name something that people get removed from their body.", false,
            ("Mole", 37), ("Tattoos", 21), ("Teeth", 9), ("Tonsils", 9), ("Warts", 8), ("Hair", 6), ("Appendix", 5), ("Gall Bladder", 4)));
        list.Add(S(CategoryClassicTv, "Name something that can be engaged.", false,
            ("People", 39), ("Phone", 35), ("Toilet", 19), ("Gear", 6)));
        list.Add(S(CategoryAdultsOnly, "Name something you'd never sell even if you were flat broke.", true,
            ("Ring/Jewelry", 26), ("My body", 14), ("Drugs", 13), ("My house", 8), ("My car", 6), ("My immortal soul", 5), ("My children", 5)));
        list.Add(S(CategoryRelationships, "Name something a woman needs to have before she gets married.", false,
            ("A ring", 30), ("A guy", 21), ("A dress", 9), ("A job", 7), ("Money/Bank Account", 5), ("A blood test", 4), ("A hope chest", 4)));
        list.Add(S(CategoryClassicTv, "If your cell phone rings while you're at church, who had better be calling?", false,
            ("The Lord", 61), ("My kids", 10), ("My mother", 10), ("My sibling", 4), ("My spouse", 3), ("My boss", 3), ("The doctor", 3)));
        list.Add(S(CategoryFunny, "Name something you go outside in your bathrobe to do.", false,
            ("Get newspaper", 60), ("Take out trash", 13), ("Get the mail", 8), ("Water the lawn", 6), ("Walk/Tend to dog", 3), ("Talk to neighbor", 3), ("Get kids lunch", 3)));
        list.Add(S(CategoryEveryday, "Name something you'd hate to discover had expired.", false,
            ("Driver's license", 37), ("Milk", 18), ("Credit card", 12), ("Insurance", 7), ("Car registration", 5), ("My own life", 3)));
        list.Add(S(CategoryClassicTv, "What would be the worst thing to be allergic to?", false,
            ("Food", 32), ("People", 17), ("Water", 12), ("Animals", 7), ("Money", 7)));
        list.Add(S(CategoryEveryday, "Name something people have less of as they get older.", false,
            ("Hair", 40), ("Energy/Vitality", 12), ("Teeth", 9), ("Appetite", 9), ("Patience", 7)));
        list.Add(S(CategoryClassicTv, "Name something the laziest person in the world might put next to their bed so they can roll over and use it.", false,
            ("Remote control/TV", 34), ("Toilet", 28), ("Refrigerator", 9), ("Telephone", 7), ("Microwave", 3)));
        list.Add(S(CategoryFood, "Name a food that's sloppy to eat.", false,
            ("Sloppy Joes", 43), ("Spaghetti", 22), ("Soup/Chili", 6), ("Ribs", 6), ("Pizza", 5)));
        list.Add(S(CategoryClassicTv, "Name something that's good about living alone.", false,
            ("Freedom", 26), ("Peace", 25), ("Privacy", 17), ("Less To Clean", 13), ("Control Of Food", 6), ("Control Of Remote", 4)));
        list.Add(S(CategoryClassicTv, "Fill in the blank: It's hard to find a good ______.", false,
            ("Man", 44), ("Woman", 10), ("Job", 8), ("Haircut", 5), ("Maid", 5)));
        list.Add(S(CategoryFunny, "What's the shabbiest thing you own?", false,
            ("Clothes", 63), ("Car", 12), ("Furniture", 7), ("Family Member", 3), ("Room", 3), ("Curtains", 2)));
        list.Add(S(CategoryClassicTv, "Name a complaint people have about hospitals.", false,
            ("Food", 29), ("Wait", 16), ("Cost", 14), ("Smell", 12), ("Service", 10), ("Nurses", 4)));
        list.Add(S(CategoryFunny, "What's the weirdest thing you've found at the bottom of your bag?", false,
            ("A forgotten sandwich from last summer", 25), ("A sock that went missing three years ago", 19), ("A love letter to a fictional character", 17), ("A portal to an alternate dimension", 5)));
        list.Add(S(CategoryFunny, "Name something that's really, really hairy.", false,
            ("Ape", 38), ("Dog", 27), ("Human", 15), ("Cat", 7), ("Bear", 5), ("Skunk", 3)));
        list.Add(S(CategoryFood, "Name something that can ruin dinner.", false,
            ("Burnt food", 37), ("Phone call", 11), ("Fight", 9), ("Snacking before", 7), ("Hair in food", 6), ("Guest is late", 4)));
        list.Add(S(CategoryRelationships, "Name something your husband tries to fix but often just makes it worse.", false,
            ("Plumbing", 41), ("Car", 13), ("TV", 9), ("Relationship", 6), ("Fight", 5), ("Dinner", 4)));
        list.Add(S(CategoryClassicTv, "Name a noise that people can't prevent themselves from making.", false,
            ("Burp", 29), ("Sneeze", 26), ("Snore", 10), ("Passing Gas", 10), ("Hiccup", 9), ("Cough", 4)));
        list.Add(S(CategoryRelationships, "Name something that 'ties you down'.", false,
            ("Having baby", 27), ("Work", 18), ("Significant other", 15), ("Rope", 14), ("Bills", 9), ("Pet", 3)));
        list.Add(S(CategoryClassicTv, "Name something people try to get out of.", false,
            ("Jury duty", 30), ("Work", 18), ("Bills", 7), ("Bad relationships", 7), ("Traffic tickets", 6), ("Debt", 5)));
        list.Add(S(CategoryClassicTv, "Tell me something that can be frustrating to use for the very first time.", false,
            ("Computer/Internet", 23), ("DVD Player/VCR", 13), ("Car", 11), ("Tools", 7), ("Video game", 6), ("Can opener", 6)));
        list.Add(S(CategoryEveryday, "Name an activity that many people do while half asleep.", false,
            ("Watch TV", 22), ("Snore", 17), ("Talk", 12), ("Walk", 7), ("Read", 6)));
        list.Add(S(CategoryEveryday, "Name something you might catch up on.", false,
            ("Reading", 30), ("Sleep", 29), ("Bills", 9), ("Housework/Chores", 8), ("Soap Opera/TV", 6), ("Work", 5)));
        list.Add(S(CategorySports, "Something people always run out of when having a party.", false,
            ("Drinks/Alcohol", 45), ("Ice", 31), ("Food", 9), ("Cups/Glasses", 4), ("Toilet paper", 3), ("Napkins", 3)));
        list.Add(S(CategoryClassicTv, "Name a place you'd hate to be when you receive a call on your cell phone.", false,
            ("Bathroom", 21), ("Church", 20), ("Car/Driving", 17), ("Movie/Theatre", 9), ("Work", 6)));
        list.Add(S(CategoryClassicTv, "Name something that people stretch.", false,
            ("Legs/Bodies", 44), ("Rubber band", 22), ("Budget/Money", 12), ("Clothes/Shoes", 11), ("The truth", 7)));
        list.Add(S(CategoryFunny, "Name an excuse people give for being late that's too ridiculous to be true.", false,
            ("Got stuck in a time warp", 35), ("Alien abduction", 14), ("Chased by a swarm of bees", 11), ("Accidentally joined a parade", 7)));
        list.Add(S(CategoryClassicTv, "Tell me something that looks terrible when it's wet.", false,
            ("Dogs/Pets", 43), ("Hair", 36), ("Clothes/Shoes", 12), ("Bread", 4), ("Newspaper", 2)));
        list.Add(S(CategoryClassicTv, "Name something that shakes.", false,
            ("Jello", 34), ("Person/Dancer", 26), ("Earth/Earthquake", 9), ("Baby's rattle", 7), ("Leaves/Tree", 5), ("Dog", 4), ("Old Car", 4)));
        list.Add(S(CategoryClassicTv, "Name something people take out.", false,
            ("Trash", 40), ("Food", 31), ("Money/Loan", 9), ("Dog/Pet", 8), ("Spouse/Mate", 5), ("Library books", 2), ("Life insurance", 2)));
        list.Add(S(CategoryKids, "Name things you never want your kid to bring home.", false,
            ("Lice", 28), ("Cat/Dog", 24), ("Bad report card/failing grade", 19), ("Germs", 13), ("Cops", 8), ("Boyfriend/girlfriend", 3)));
        list.Add(S(CategoryAdultsOnly, "Name something you have that you wish worked better.", true,
            ("Car", 20), ("Computer", 11), ("TV/Remote", 9), ("My Body", 8), ("Washer", 6), ("Cell Phone/Phone", 5)));
        list.Add(S(CategoryClassicTv, "Tell me something that often doesn't start when it's supposed to.", false,
            ("Car", 52), ("Movie", 7), ("Wedding", 7), ("Lawn mower", 7), ("Meeting", 5), ("Sporting event", 4)));
        list.Add(S(CategoryClassicTv, "Name something men hate losing.", false,
            ("Money/Wallet", 29), ("Hair", 26), ("Keys", 14), ("Women", 10), ("Jobs", 5), ("Arguments", 4)));
        list.Add(S(CategoryClassicTv, "Name something that people spread.", false,
            ("Germs/Diseases", 30), ("Butter", 25), ("Rumors/Gossip", 18), ("Peanut Butter", 9), ("Jelly", 6), ("Mayonnaise", 5)));
        list.Add(S(CategoryWork, "Name something you'd skip if you were late for work.", false,
            ("Breakfast/Coffee", 80), ("Taking shower", 6), ("Answering phone", 3), ("Brushing teeth", 3), ("News/Newspaper", 2), ("Putting on makeup", 2)));
        list.Add(S(CategoryEveryday, "Name something people let pile up.", false,
            ("Laundry/Ironing", 51), ("Dishes", 13), ("Mail/Correspond", 10), ("Bills", 10)));
        list.Add(S(CategoryClassicTv, "Name something that is hard to do with your eyes open.", false,
            ("Sleep", 51), ("Sneeze", 31), ("Kissing", 14), ("Swimming", 4)));
        list.Add(S(CategoryAdultsOnly, "Name something parents say is too short.", true,
            ("Childhood", 29), ("Daughter's skirt", 28), ("Summer", 17), ("Money", 11), ("Life", 10), ("Temper", 5)));
        list.Add(S(CategorySports, "Name something people lose on a roller coaster.", false,
            ("Money", 29), ("Their lunch", 18), ("Hat", 12), ("Sunglasses", 10), ("Keys", 10), ("Shoe", 6), ("Jewelry", 5)));
        list.Add(S(CategoryClassicTv, "Name something that comes in sevens.", false,
            ("Dwarfs", 28), ("Deadly sins", 23), ("World wonders", 15), ("Days per week", 14), ("Seas", 9), ("Continents", 5)));
        list.Add(S(CategoryAdultsOnly, "Name something men probably lie about most.", true,
            ("Age", 42), ("Being Single", 20), ("Income", 19), ("Success With Women", 6), ("Job Title", 5), ("Weight", 5)));
        list.Add(S(CategoryClassicTv, "Name something people postpone doing for as long as possible.", false,
            ("Bills", 36), ("Cleaning", 27), ("Getting Married", 8), ("Going To Dentist", 8), ("Going To Doctor", 5)));
        list.Add(S(CategoryClassicTv, "Name something you get on from time to time.", false,
            ("Airplane", 16), ("Bus", 15), ("Bicycle", 12), ("Scale", 7), ("High Horse", 6), ("Subway", 5), ("Diet", 5), ("Computer", 5)));
        list.Add(S(CategoryClassicTv, "Name something you only want to do once.", false,
            ("Die", 23), ("Get married", 16), ("Skydive", 14), ("Go on trip", 8), ("Surgery", 4), ("Go to jail", 3), ("Bungee jump", 3)));
        list.Add(S(CategoryClassicTv, "Name a reason it might hurt to smile.", false,
            ("Dental work", 49), ("Chapped lips", 14), ("Hurt", 11), ("Canker", 9), ("Feeling sad", 6), ("Sunburn", 5)));
        list.Add(S(CategoryFunny, "Name a bizarre use for a rubber chicken.", false,
            ("Professional doorstop", 26), ("Stand-up comedy partner", 19), ("Substitute for a car horn", 16), ("Martial arts training dummy", 13), ("A conversation starter at job interviews", 10)));
        list.Add(S(CategoryFunny, "If you could have a remote control for life, what's the first button you'd add?", false,
            ("Pause button for awkward moments", 27), ("Fast-forward through traffic button", 21), ("Instant pizza delivery button", 18), ("Rewind to relive great memories button", 15), ("Mute annoying people button", 10)));
        list.Add(S(CategoryKids, "Name a specific chore kids do in order to get an allowance.", false,
            ("Wash dishes", 44), ("Take out trash", 26), ("Clean room", 15), ("Mow lawn", 10)));
        list.Add(S(CategoryKids, "If Einstein failed a subject in school, what might it have been?", false,
            ("English/language", 41), ("Physical ed", 34), ("Art", 13), ("History", 9)));
        list.Add(S(CategoryClassicTv, "Name something that can be stuffed.", false,
            ("Turkey", 45), ("Animals", 41), ("Pillows", 5), ("Eggs", 4)));
        list.Add(S(CategorySports, "Name something people catch.", false,
            ("Illness", 41), ("Fish", 36), ("Balls", 15), ("Bouquet", 3)));
        list.Add(S(CategoryRelationships, "Name a synonym for marriage that doesn't make it sound fun.", false,
            ("Ball and chain", 57), ("Tie the knot", 23), ("Hitched", 12), ("Tied down", 3)));
        list.Add(S(CategoryKids, "Name something a child says when they do something wrong.", false,
            ("I'm Sorry", 56), ("Whoops", 23), ("Uh Oh", 12), ("I Didn't Do It", 8)));
        list.Add(S(CategoryKids, "Name something a kid might bury in the backyard.", false,
            ("Toy", 60), ("Pet", 18), ("Money", 17), ("Time capsule", 3)));
        list.Add(S(CategoryRelationships, "Complete this sentence: The key to a successful marriage is ____ing together.", false,
            ("Sleeping", 59), ("Working", 15), ("Talking", 13), ("Laughing", 9)));
        list.Add(S(CategoryWork, "What might you do for a gift if you're short on cash?", false,
            ("Homemade gift", 47), ("Give a card", 36), ("Charge it", 7), ("Re-gift", 5)));
        list.Add(S(CategoryEveryday, "Name something people let soak overnight.", false,
            ("Clothes", 44), ("Food/beans", 21), ("Dishes", 15), ("Dentures", 9)));
        list.Add(S(CategoryFunny, "If an auctioneer had a baby, what might be her first words?", false,
            ("Sold!", 43), ("Going once... gone!", 28), ("Bid", 10), ("Do I hear...", 5)));
        list.Add(S(CategoryWork, "How can you tell immediately that an email is spam?", false,
            ("Unknown sender", 35), ("No subject", 23), ("Goes to junk", 18), ("Virus alert", 14)));
        list.Add(S(CategoryKids, "Name something humans wear, but cats look silly in.", false,
            ("Hats", 44), ("Shoes", 31), ("Glasses", 12), ("Sweater", 10)));
        list.Add(S(CategoryKids, "Name something you might climb a tree to get.", false,
            ("Cat", 42), ("Fruit", 24), ("Ball", 21), ("Kite", 11)));
        list.Add(S(CategoryClassicTv, "Name a crime that most cops have probably committed themselves.", false,
            ("Speeding", 58), ("Stealing", 34), ("Jaywalking", 3), ("Littering", 3)));
        list.Add(S(CategoryKids, "Name a kind of tree that would look silly to have as a Christmas tree.", false,
            ("Oak Tree", 48), ("Palm Tree", 32), ("Maple Tree", 13), ("Fruit Tree", 5)));
        list.Add(S(CategoryRelationships, "Which phrase from their wedding vows do people have the hardest time following?", false,
            ("Honor And Obey", 41), ("Til Death Do Us Part", 29), ("For Richer Or Poorer", 18), ("Sickness And Health", 9)));
        list.Add(S(CategoryWork, "Which places do politicians often say are 'overcrowded'?", false,
            ("Prisons", 46), ("Classrooms", 40), ("Hospitals/ER", 11)));


        // =========================================================================
        // 13. PLAYFAMILYFEUD CATEGORIZED GAME MAKER COLLECTION (348 unique surveys)
        // =========================================================================
        list.Add(S(CategoryEveryday, "Name a specific item in your house that's too big to throw away in the trash can.", false,
            ("Television", 29), ("Couch", 17), ("Refrigerator", 15), ("Microwave", 14), ("Table", 8), ("Bed", 8)));
        list.Add(S(CategoryEveryday, "Name something that you would find washed up on a beach.", false,
            ("Shells", 37), ("Whale", 27), ("Message In A Bottle", 16), ("Seaweed", 11), ("Trash", 4)));
        list.Add(S(CategoryEveryday, "Tell me something in a teenager's room that they wouldn't want touched?", false,
            ("Diary", 34), ("Music", 25), ("Computer", 20), ("Clothes", 11), ("Magazines", 6), ("TV", 3)));
        list.Add(S(CategoryEveryday, "Name something specific that takes longer to dry, than to wash.", false,
            ("Hair", 35), ("Jeans", 28), ("Towels", 14), ("Blankets", 11), ("Car", 4), ("Dishes", 4), ("Dog", 3)));
        list.Add(S(CategoryEveryday, "Which item of clothing will you wear more than once before washing it?", false,
            ("Jeans", 57), ("Shirt", 18), ("Coat", 9), ("Bra", 8), ("Socks", 6)));
        list.Add(S(CategoryEveryday, "What square object in your home could you not live without?", false,
            ("TV", 37), ("Computer", 17), ("Microwave", 15), ("Stove", 14), ("Table", 12), ("Washer", 3)));
        list.Add(S(CategoryEveryday, "Name the room in your house that's used the least.", false,
            ("Living Room", 38), ("Dining Room", 26), ("Extra Bedroom", 9), ("Attic", 6), ("Bedroom", 5), ("Storage Room", 4), ("Den", 4)));
        list.Add(S(CategoryEveryday, "Name something you would allow the house sitter to use while at your place.", false,
            ("Phone", 40), ("TV", 35), ("Bathroom", 12), ("Computer", 8), ("Bed", 3)));
        list.Add(S(CategoryEveryday, "Besides lights, name something in your house that wouldn't work if the electricity went out.", false,
            ("TV", 40), ("Refrigerator", 27), ("Clock", 9), ("Computer", 7), ("Telephone", 6), ("Stereo", 5)));
        list.Add(S(CategoryEveryday, "Name a famous building that's big enough to house a dinosaur.", false,
            ("Empire State Bldg", 38), ("White House", 28), ("Sears Tower", 17), ("Eiffel Tower", 9), ("Buckingham Palace", 5)));
        list.Add(S(CategoryClassicTv, "Name something that grows without being watered.", false,
            ("Hair", 28), ("Weeds", 25), ("Cactus", 19), ("People", 17), ("Nails", 3)));
        list.Add(S(CategoryClassicTv, "Name something a king has, but most men don't.", false,
            ("Crown", 53), ("Castle", 11), ("Marriage to queen", 10), ("Throne", 6), ("Riches", 6), ("Servants", 4), ("Command", 3)));
        list.Add(S(CategoryClassicTv, "Name something people brag about.", false,
            ("Kids", 30), ("Income", 22), ("Their job", 14), ("Bodies", 12), ("Their cars", 9), ("Sports ability", 7)));
        list.Add(S(CategoryClassicTv, "Name a type of magazine that you'd be surprised to see a supermodel browsing through.", false,
            ("Sports", 26), ("Car", 19), ("Cooking", 18), ("Men's Mag", 13), ("News/Politics", 11), ("Hunting/Fishing", 7)));
        list.Add(S(CategoryClassicTv, "Name something people do to let you know they're bored.", false,
            ("Yawn", 45), ("Sigh", 22), ("Sleep", 10), ("Roll Their Eyes", 9), ("Twiddle Thumbs", 4), ("Tap Fingers", 3), ("Look At Watch", 3)));
        list.Add(S(CategoryClassicTv, "Name something people associate with Niagara Falls.", false,
            ("Waterfall", 74), ("Honeymoon", 11), ("Weddings", 8), ("Barrels", 5), ("Vacation", 2)));
        list.Add(S(CategoryClassicTv, "Name a complaint a customer might have about a bar they're at.", false,
            ("Too Much Smoke", 27), ("Noise", 23), ("Bad Service", 18), ("Watery Drinks", 8), ("Expensive Drinks", 7), ("Too Rowdy", 6)));
        list.Add(S(CategoryClassicTv, "Name something associated with Jimmy Carter.", false,
            ("President", 48), ("Peanuts", 32), ("White House", 5), ("Amy Carter", 3), ("Habitat For Humanity", 3), ("Peace Negotiations", 2), ("Roslynn Carter", 2)));
        list.Add(S(CategoryClassicTv, "Name something that even a very small town usually has one of.", false,
            ("Gas Station", 25), ("Post Office", 21), ("Bank", 15), ("Church", 14), ("Grocery Store", 9), ("Bar", 8), ("Police Station", 4)));
        list.Add(S(CategoryClassicTv, "Name a place people might go for peace and quiet.", false,
            ("Library", 48), ("Park", 16), ("Church", 14), ("Bedroom", 13), ("Beach", 7)));
        list.Add(S(CategoryClassicTv, "Name someone you only see once a year.", false,
            ("Santa Claus", 36), ("Grandparents", 26), ("Brother/Sister", 13), ("Cousins", 12), ("Eye Doctor", 4), ("Aunt/Uncle", 4)));
        list.Add(S(CategoryClassicTv, "Name someone, real or fictional, who is known for having a white beard.", false,
            ("Santa Claus", 37), ("Moses", 22), ("Uncle Sam", 20), ("Kenny Rogers", 7), ("Merlin/Wizard", 7), ("Colonel Sanders", 4)));
        list.Add(S(CategoryClassicTv, "Name something both men and women use to keep their hair in place.", false,
            ("Hairspray", 46), ("Gel", 18), ("Mousse", 11), ("Rubber Band", 9), ("Comb", 5), ("Brush", 4)));
        list.Add(S(CategoryClassicTv, "Name something a king would hate to be without.", false,
            ("Queen", 31), ("Crown", 24), ("His kingdom", 14), ("Throne", 9), ("Servants", 8), ("Fool", 7), ("Subjects", 6)));
        list.Add(S(CategoryClassicTv, "Name a gift that adults often give to each other, that would be weird to give a kid.", false,
            ("Flowers", 32), ("Alcohol", 24), ("Money", 18), ("Jewelry", 17), ("Perfume", 6)));
        list.Add(S(CategoryClassicTv, "Name something teenagers stress out about.", false,
            ("School", 38), ("Acne/Looks", 23), ("Dating", 17), ("Friends/Clique", 14), ("Parents/Rules", 6)));
        list.Add(S(CategoryClassicTv, "Name something a teen wouldn't be able to go without for a day.", false,
            ("Cell Phone", 50), ("TV", 16), ("Snacks/Food", 11), ("Video Games", 8), ("Computer", 5), ("Listening To Music", 3), ("A Loan", 3)));
        list.Add(S(CategoryClassicTv, "Tell me something that causes skin to turn red.", false,
            ("Sunburn", 37), ("Rash/Allergy", 25), ("Embarrassment", 18), ("Alcohol", 11), ("Exercise", 6)));
        list.Add(S(CategoryClassicTv, "Name an occasion for which people often end up overspending.", false,
            ("Christmas", 48), ("Wedding", 20), ("Birthday", 11), ("Vacation", 8), ("Shopping Trip", 6), ("Night Out", 4)));
        list.Add(S(CategoryClassicTv, "Name something California has more of than any other state.", false,
            ("People", 19), ("Movie Stars", 15), ("Earthquakes", 15), ("Smog", 13), ("Beach", 11), ("Palm Trees", 11), ("Sunshine", 10)));
        list.Add(S(CategoryClassicTv, "Name an instance when you fake a smile.", false,
            ("Having A Photo Taken", 34), ("Hear A Bad Joke", 18), ("Job Interview", 13), ("Upset", 12), ("Meeting New People", 12), ("Nervous", 4)));
        list.Add(S(CategoryClassicTv, "Name something or someone you'd see at a nightclub.", false,
            ("People", 19), ("Bartender", 14), ("Lights", 12), ("Drinks", 9), ("DJ", 8), ("Band", 5), ("Dancers", 5)));
        list.Add(S(CategoryClassicTv, "Name something that might take place in a large tent.", false,
            ("Circus", 51), ("Party", 17), ("Wedding", 14), ("Church", 11), ("Camping", 7)));
        list.Add(S(CategoryClassicTv, "Name the article of babies' clothing that grown adults are most shocked by when seeing its tiny size.", false,
            ("Shoes/Booties", 59), ("Diapers", 17), ("Onesie/Pajamas", 11), ("T-Shirt", 7), ("Bib", 3)));
        list.Add(S(CategoryClassicTv, "Name an activity that's more fun to do when it's raining outside.", false,
            ("Play Football", 17), ("Dance", 16), ("Swim", 15), ("Sleep", 13), ("Read", 11), ("Watch TV/Movie", 10), ("Jog", 9)));
        list.Add(S(CategoryClassicTv, "Name another word for toilet.", false,
            ("John", 37), ("Commode", 18), ("Potty", 14), ("Can", 12), ("Latrine", 7), ("Loo", 4), ("Bathroom", 2)));
        list.Add(S(CategoryClassicTv, "Name the worst part about riding the bus.", false,
            ("Crowded", 30), ("Stinky", 18), ("Bumpy", 12), ("Noise", 12), ("Takes Longer", 7), ("Hot", 6), ("Bus Fare", 6)));
        list.Add(S(CategoryClassicTv, "Name something a mobster might have a tattoo of.", false,
            ("Gun", 45), ("Mom", 26), ("Skull", 9), ("Snake", 5), ("Cross", 4), ("Money", 4)));
        list.Add(S(CategoryAdultsOnly, "Name something in a woman's purse that a man would never ask to borrow.", true,
            ("Lip Stick", 43), ("Tampons", 36), ("Compact", 7), ("Eyelash Curler", 4), ("Perfume", 4)));
        list.Add(S(CategoryClassicTv, "Name something your spouse might get mad at you for doing too much.", false,
            ("Talking", 27), ("Shopping/Spending", 21), ("Drinking", 18), ("Sleeping", 16), ("Spending Money", 9), ("Watching TV", 6)));
        list.Add(S(CategoryClassicTv, "Name something you've ridden on only a handful of times in your life.", false,
            ("Horse", 35), ("Airplane", 33), ("Roller Coaster", 21), ("Motorcycle", 14), ("Train", 4)));
        list.Add(S(CategoryClassicTv, "Name something you'd find on the cover of a novel.", false,
            ("Authors Name", 44), ("Title", 38), ("Blurb", 8), ("Picture", 6), ("On Best seller List", 4)));
        list.Add(S(CategoryClassicTv, "Name a term that uses the word \"shot.\"", false,
            ("Shotgun", 28), ("Hot Shot", 25), ("Long Shot", 20), ("Shot Glass", 14), ("Sling Shot", 12), ("Shot In The Dark", 4)));
        list.Add(S(CategoryClassicTv, "Name something Hawaiians do to celebrate winter.", false,
            ("Lu'au", 30), ("Dance", 28), ("Surf", 14), ("Party", 11), ("Decorate", 8), ("Swim", 3)));
        list.Add(S(CategoryClassicTv, "Name something people do with a deck of cards.", false,
            ("Shuffle", 43), ("Play Poker", 24), ("Play Solitaire", 10), ("Deal", 7), ("Do Tricks", 6), ("Gamble", 3)));
        list.Add(S(CategoryClassicTv, "Name something about Rapunzel's hair she might've worried about.", false,
            ("Length", 28), ("Tangles", 17), ("Falling Out", 17), ("Split Ends", 10), ("Lice", 9), ("Combing It", 8), ("Cutting It", 6)));
        list.Add(S(CategoryClassicTv, "Name a place that might be dimly lit.", false,
            ("Restaurant", 42), ("Bar", 31), ("Movie Theater", 11), ("Basement", 5), ("Alley", 4)));
        list.Add(S(CategoryClassicTv, "Where might you be if you're sitting in a cramped spot for a long time?", false,
            ("Car", 33), ("Airplane", 30), ("Bus", 19), ("Train", 5), ("Church", 4), ("Jail", 3), ("School", 3)));
        list.Add(S(CategoryClassicTv, "Name a term that you'd look like a fool for not knowing while bowling.", false,
            ("Strike", 69), ("Spare", 8), ("Turkey", 8), ("Gutter Ball", 6), ("Pin", 5)));
        list.Add(S(CategoryClassicTv, "Name something you want to know when you run into a friend you haven't seen in years?", false,
            ("Married?", 31), ("How Are You?", 29), ("Your Name Again...?", 16), ("Have Kids?", 12), ("What Do You Do?", 9)));
        list.Add(S(CategoryClassicTv, "Name something that causes your spouse to snore worse than usual.", false,
            ("Cold/Allergies", 40), ("Alcohol", 28), ("Exhaustion", 21), ("Sleeping On Back", 6), ("Stress", 4)));
        list.Add(S(CategoryClassicTv, "Name something you might cut out of your morning routine if you were in a big hurry.", false,
            ("Breakfast", 42), ("Makeup", 14), ("Shower", 14), ("Doing Dishes", 11), ("Coffee", 6), ("Exercise", 5)));
        list.Add(S(CategoryClassicTv, "Name something you'd expect to pay for at Disneyland.", false,
            ("Food", 38), ("Admissions", 28), ("Souvenirs", 6), ("Toys", 5), ("Parking", 2)));
        list.Add(S(CategoryClassicTv, "Name something teenagers do that they'll kick themselves for later in life.", false,
            ("Drink/Smoke", 28), ("Bad Grades", 20), ("Put Off College", 14), ("Drop Out", 14), ("Date Too Soon", 12), ("Get A Tattoo", 9)));
        list.Add(S(CategoryClassicTv, "Name something that expands in the microwave.", false,
            ("Popcorn Bag", 48), ("Bread", 13), ("Hot Dog", 13), ("Plastic", 13), ("Marshmallow", 11)));
        list.Add(S(CategoryClassicTv, "Name something that gets delivered to your door.", false,
            ("Mail", 30), ("Pizza", 28), ("Newspaper", 14), ("Package", 11), ("Flowers", 9), ("Milk", 5)));
        list.Add(S(CategoryClassicTv, "Tell me a fictional character whose name includes the word \"little\"?", false,
            ("Stuart Little", 43), ("Little Bo Peep", 26), ("Little John", 8), ("Chicken little", 6), ("Lil red Riding Hood", 6), ("Little Boy Blue", 5)));
        list.Add(S(CategoryAdultsOnly, "Name something a truck driver might have to go without for a while.", true,
            ("Bathroom Break", 28), ("Comfortable Bed", 22), ("A Meal", 18), ("Intimacy", 13), ("A Bath", 8), ("Home", 6)));
        list.Add(S(CategoryClassicTv, "Name a type of footwear that doesn't have laces.", false,
            ("Sandals", 65), ("Slippers", 11), ("Loafers", 9), ("Boots", 5), ("Clogs", 4), ("Heels", 3)));
        list.Add(S(CategoryClassicTv, "What do roommates fight about most often?", false,
            ("Bills", 34), ("Cleaning", 28), ("Food", 19), ("Bathroom", 5), ("Noise", 3)));
        list.Add(S(CategoryClassicTv, "Name a type of tree that looks pretty in the fall.", false,
            ("Oak", 33), ("Maple", 22), ("Pine", 15), ("Apple", 14), ("Evergreen", 6), ("Spruce", 5), ("Elm", 4)));
        list.Add(S(CategoryClassicTv, "Name a symptom that would cause you to say, \"i think i'm coming down with something.\"", false,
            ("Runny Nose", 19), ("Coughing", 17), ("Fever", 14), ("Sneezing", 14), ("Sore Throat", 10), ("Stuffy Head", 9), ("Chills", 6)));
        list.Add(S(CategoryClassicTv, "What is the best part of a 4th of July parade?", false,
            ("Fireworks", 41), ("Floats", 26), ("Candy", 19), ("Music", 7), ("Costumes", 3), ("Fire Trucks", 3)));
        list.Add(S(CategoryClassicTv, "Name a place where it'd be smart for a lawyer to advertise.", false,
            ("Jail", 35), ("Court", 31), ("TV", 11), ("Billboard", 9), ("Hospital", 7)));
        list.Add(S(CategoryClassicTv, "Name something that's usually fruit-flavored.", false,
            ("Gum/Candy", 44), ("Juice", 22), ("Jell O", 10), ("Soda", 6), ("Ice Cream", 5)));
        list.Add(S(CategoryAdultsOnly, "Name something you were afraid to do for the first time.", true,
            ("Drive", 42), ("Kiss/Intimacy", 27), ("Swim", 11), ("Ride A Bike", 6), ("Go To School", 5), ("Get On A Plane", 4)));
        list.Add(S(CategoryClassicTv, "Name something models and wrestlers both do.", false,
            ("Pose", 35), ("Work Out", 30), ("Act", 13), ("Dress Up", 8), ("Fight", 7), ("Strut", 4)));
        list.Add(S(CategoryClassicTv, "Name the first bill you pay each month?", false,
            ("Rent", 41), ("Mortgage", 20), ("Utilities", 11), ("Car Payment", 9), ("Phone", 7), ("Credit", 5)));
        list.Add(S(CategoryClassicTv, "Name something people do to keep warm in the winter.", false,
            ("Snuggle", 28), ("Drink Hot Cocoa", 25), ("Build A Fire", 25), ("Turn Up Heat", 7), ("Wear A Coat", 7), ("Exercise", 4), ("Blanket", 3)));
        list.Add(S(CategoryClassicTv, "Name something people trade.", false,
            ("Cars", 29), ("Trading Cards", 28), ("Phone Numbers", 13), ("Dance Partners", 8), ("Stocks", 8), ("Secrets", 7)));
        list.Add(S(CategoryClassicTv, "Name something specific a teen might do that shows they're rebelling.", false,
            ("Try A Cigarette", 35), ("Stay Out Late", 19), ("Dye Hair", 9), ("Run Away", 8), ("Sneak Out", 7), ("Talk Back", 6), ("Tattoo", 5)));
        list.Add(S(CategoryClassicTv, "Name an activity that you wear comfortable shoes for.", false,
            ("Running", 29), ("Walking", 27), ("Dancing", 25), ("Sports", 10), ("Exercise", 5), ("Shopping", 3)));
        list.Add(S(CategoryClassicTv, "Name something you'd expect to see a lot of in Hawaii.", false,
            ("Beaches", 25), ("Flower Necklace", 25), ("Palm Trees", 15), ("Water", 9), ("Hula Dancers", 7), ("Girls In Bikinis", 7), ("Pineapples", 7)));
        list.Add(S(CategoryClassicTv, "Name an expression that begins with the word \"first.\"", false,
            ("...Come,First Served", 24), ("First Love", 17), ("First Class", 9), ("First Things First", 9), ("First Time", 9), ("First Kiss", 9), ("First Base", 9)));
        list.Add(S(CategoryClassicTv, "Besides clothes, name something the 50 foot woman might have trouble finding in her size.", false,
            ("Shoes", 54), ("Car", 12), ("A 50 foot man", 11), ("Bed", 8), ("Sunglasses", 5), ("House", 4)));
        list.Add(S(CategoryClassicTv, "Name something on TV that causes people to yell at their screens.", false,
            ("Ball Game", 46), ("Commercials", 17), ("Boxing Match", 12), ("News", 10), ("Politics", 5), ("Horror Movie", 5), ("Game Show", 3)));
        list.Add(S(CategoryClassicTv, "Name something you'd find in a scientist's lab.", false,
            ("Test Tubes", 26), ("Beakers", 23), ("Microscope", 18), ("Chemicals", 12), ("Bunsen Burners", 8), ("Lab Coat", 6), ("Goggles", 4)));
        list.Add(S(CategoryClassicTv, "Name a specific object on which you might see the word \"caution.\"", false,
            ("Road Sign", 51), ("Yellow Tape", 20), ("Wet Floor Sign", 10), ("Hot Drink", 15), ("Poisonous Substance", 4)));
        list.Add(S(CategoryClassicTv, "Name a place where everyone seems to be in a good mood.", false,
            ("Place Of Worship", 25), ("Bar", 24), ("Amusement park", 22), ("Party", 15), ("Beach", 8)));
        list.Add(S(CategoryClassicTv, "If Fred Flintstone was your neighbor, name something you wouldn't ask to borrow.", false,
            ("Car", 45), ("Clothes/Shoes", 24), ("Food", 15), ("Lawn Mower", 8), ("Phone", 3)));
        list.Add(S(CategoryClassicTv, "Name something people do before bed that makes it hard to sleep.", false,
            ("Eat", 46), ("Drink Coffee", 32), ("Watch TV", 9), ("Shower", 6), ("Exercise", 5)));
        list.Add(S(CategoryClassicTv, "What might you find in a briefcase that would make you think it belonged to a spy?", false,
            ("Weapon", 44), ("Camera", 18), ("Money", 13), ("Magnifying Glass", 8), ("Binoculars", 6), ("Spy Glasses", 4), ("Tape Recorder", 4)));
        list.Add(S(CategoryClassicTv, "At an awards show, name something celebs might be doing when the camera pans on them.", false,
            ("Smiling", 62), ("Waving", 11), ("Posing", 10), ("Crying", 5), ("Clapping", 3), ("Kissing Date", 3)));
        list.Add(S(CategoryClassicTv, "Name something in a Casino that may give you a headache.", false,
            ("Noise", 39), ("Smoke", 28), ("Flashing Lights", 15), ("Slot Machines", 13), ("Alcohol", 3)));
        list.Add(S(CategoryClassicTv, "Other than an alarm, what do people use to wake them up?", false,
            ("Cell Phone", 38), ("Radio", 22), ("Rooster", 21), ("Sun", 11), ("Cat/Dog", 6)));
        list.Add(S(CategoryClassicTv, "Name a way you can tell a storm is coming.", false,
            ("Dark Clouds/Sky", 61), ("Lightning", 18), ("Wind Changes", 5), ("Smell", 4), ("Drizzling", 3)));
        list.Add(S(CategoryClassicTv, "Name something you might find under a rock.", false,
            ("Worm", 30), ("Ants", 27), ("Spider", 12), ("Dirt", 11), ("Roly Poly", 9), ("Slug", 4)));
        list.Add(S(CategoryClassicTv, "Name something you wouldn't leave in your car on a hot day.", false,
            ("Dog", 31), ("Child", 24), ("Chocolate", 18), ("Ice Cream", 18), ("Milk", 6)));
        list.Add(S(CategoryClassicTv, "Name something an amusement park has a lot of.", false,
            ("Rides", 43), ("People", 24), ("Games/Prizes", 15), ("Junk Food", 8), ("Rest Rooms", 4), ("Lines", 3)));
        list.Add(S(CategoryClassicTv, "Name something women do to their hair.", false,
            ("Dye it", 31), ("Curl it", 27), ("Wash it", 13), ("Cut it", 10), ("Brush it", 9), ("Braid it", 4)));
        list.Add(S(CategoryClassicTv, "Name someone who owes you a big apology.", false,
            ("Friend", 20), ("Romantic Interest", 18), ("Ex", 17), ("Sibling", 16), ("Child", 13), ("Parent", 11)));
        list.Add(S(CategoryClassicTv, "Name something you hate to find when you open your freezer.", false,
            ("No Food", 36), ("Spoiled Food", 24), ("Frost", 11), ("Empty Ice Tray", 10), ("Food Is Thawed", 9), ("Exploded Can", 7)));
        list.Add(S(CategoryClassicTv, "Name something you can't do while you're in the dentist's chair.", false,
            ("Talking", 56), ("Eat", 19), ("Move", 10), ("Sleep", 8), ("Sing", 6)));
        list.Add(S(CategoryClassicTv, "Name something you see a lot of when you look out the window on a long car ride.", false,
            ("Trees", 41), ("Vehicles", 26), ("Fields", 9), ("Cows", 8), ("Road", 6), ("Billboards", 4), ("Mountains", 3)));
        list.Add(S(CategoryClassicTv, "What was your worst nightmare about?", false,
            ("Death", 29), ("Monster", 26), ("Falling", 24), ("Ghosts", 9), ("Spiders", 4), ("Clowns", 4), ("Witches", 3)));
        list.Add(S(CategoryClassicTv, "Name something you do each day, but you never see soap opera characters doing.", false,
            ("Laundry", 31), ("Clean", 22), ("Eat", 14), ("Go to work", 10), ("Sleep", 8), ("Use Bathroom", 7), ("Shop", 5)));
        list.Add(S(CategoryClassicTv, "Real or fictional, name someone who's associated with a lamb.", false,
            ("Mary", 71), ("Jesus", 8), ("Little Bo Peep", 6), ("Shepherd", 5), ("Lambchop (puppet)", 4)));
        list.Add(S(CategoryClassicTv, "Name a fictional character with two identities.", false,
            ("Superman", 35), ("Jekyll & Hyde", 33), ("Batman", 17), ("Spiderman", 5), ("Hulk", 3)));
        list.Add(S(CategoryClassicTv, "What might you put in the yard if you had nosey neighbors?", false,
            ("Fence", 51), ("Dog", 27), ("Camera", 5), ("Trees", 4), ("Trespassing Sign", 4), ("Bushes", 3), ("Sprinkler", 3)));
        list.Add(S(CategoryClassicTv, "Name something you'd need if you wanted to run for president.", false,
            ("Money", 66), ("Education", 12), ("Votes", 5), ("Running Mate", 3), ("Gift Of Gab", 2), ("Be A Citizen", 2), ("Clean Background", 2)));
        list.Add(S(CategoryClassicTv, "Name an article of clothing people get fitted for.", false,
            ("Suit", 35), ("Tux", 26), ("Wedding Dress", 16), ("Jacket", 15), ("Pants", 8)));
        list.Add(S(CategoryClassicTv, "In which profession do you often find people with wacky hair?", false,
            ("Hair Stylist", 45), ("Musician", 26), ("Clown", 15), ("Scientist", 5), ("Model", 3), ("Comedian", 3)));
        list.Add(S(CategoryClassicTv, "Name something you wear that covers your ears.", false,
            ("Ear Muffs", 50), ("Hat", 35), ("Headphones", 5), ("Scarf", 4), ("Hood", 3)));
        list.Add(S(CategoryClassicTv, "Name something that goes well with a juicy steak.", false,
            ("Baked Potato", 41), ("Salad", 12), ("Fries", 10), ("Wine", 10), ("Beer", 9), ("Steak Sauce", 8), ("Mushrooms", 7)));
        list.Add(S(CategoryClassicTv, "Name something people might do with a rental car that they wouldn't do with their own car.", false,
            ("Speed", 40), ("Not Clean It", 15), ("Travel Far", 13), ("Smoke In It", 9), ("Crash It", 7), ("Drive Recklessly", 7)));
        list.Add(S(CategoryClassicTv, "What can you consult for directions when you're lost?", false,
            ("Map", 55), ("GPS", 27), ("Gas station Attendant", 8), ("Police", 6), ("Compass", 3)));
        list.Add(S(CategoryClassicTv, "Name something ugly that can grow on your feet.", false,
            ("Corn", 38), ("Athletes Foot", 30), ("Wart", 19), ("Bunion", 7), ("Ingrown Toenail", 6)));
        list.Add(S(CategoryClassicTv, "Name something that a germophobe would hate to share.", false,
            ("Food/Drink", 41), ("Bathroom", 16), ("Lip Balm/Makeup", 12), ("Toothbrush", 12), ("Towel/Washcloth", 9), ("Comb/Brush", 5), ("Headphones", 3)));
        list.Add(S(CategoryClassicTv, "Name something you should always carry extra of when flying by plane.", false,
            ("Money", 38), ("Change Of Clothes", 23), ("Snacks", 17), ("Gum", 10), ("Tissue", 7)));
        list.Add(S(CategoryClassicTv, "Name something a kid's moustache is often made of.", false,
            ("Milk", 43), ("Fake Hair", 21), ("Marker/Pen", 14), ("Plastic", 7), ("Kool Aid", 5), ("Ketchup", 3)));
        list.Add(S(CategoryClassicTv, "Name a phrase that begins with the word \"jump.\"", false,
            ("Jump Rope", 25), ("Jumpstart", 23), ("Jump Up", 15), ("Jumping Jacks", 14), ("Jump For Joy", 9), ("Jump The Broom", 6), ("Jump The Gun", 4)));
        list.Add(S(CategoryClassicTv, "Name something Christopher Columbus might have worried about during his voyage to America.", false,
            ("Weather", 42), ("Running Out Of Food", 16), ("Sickness", 15), ("Boat Sinking", 13), ("Getting Lost", 8), ("Death", 6)));
        list.Add(S(CategoryClassicTv, "Besides tomatoes, name something you sometimes find in spaghetti sauce.", false,
            ("Mushroom", 29), ("Meat", 17), ("Garlic", 14), ("Bell Pepper", 13), ("Oregano", 8), ("Onion", 6), ("Basil", 5)));
        list.Add(S(CategoryClassicTv, "Name something people take along to make a long car ride go faster.", false,
            ("Music", 38), ("Reading Material", 27), ("Games", 14), ("Snacks", 10), ("TV/Movie", 5)));
        list.Add(S(CategoryClassicTv, "Name something that would keep you from snuggling up to your spouse in bed.", false,
            ("Sick", 25), ("Snoring", 20), ("Bad Breath", 22), ("Gas", 13), ("Cold Feet", 12), ("Body Odor", 8)));
        list.Add(S(CategoryClassicTv, "Name a different way to use leftover turkey.", false,
            ("Sandwiches", 38), ("Soup", 20), ("Turkey Salad", 16), ("Turkey Pot Pie", 14), ("Casserole", 7), ("Turkey Ala King", 3), ("Turkey Hash", 2)));
        list.Add(S(CategoryClassicTv, "Name a situation where you wouldn't want someone looking over your shoulder.", false,
            ("Test", 46), ("Office", 20), ("In The Bedroom", 18), ("ATM", 9), ("Bathroom", 3)));
        list.Add(S(CategoryClassicTv, "Name a hobby whose participants are also called \"-geeks\".", false,
            ("Chess", 42), ("Computer", 35), ("Video Games", 9), ("Math", 7), ("Band", 5)));
        list.Add(S(CategoryClassicTv, "Name something people remove from their lawn.", false,
            ("Weeds", 56), ("Dog Poop", 12), ("Grass", 10), ("Leaves", 8), ("Bugs", 4), ("Trash", 3)));
        list.Add(S(CategoryClassicTv, "Name something you might know your partner's password for.", false,
            ("E Mail", 40), ("Computer", 23), ("Bank Account", 20), ("Credit Card", 7), ("Voice Mail", 4)));
        list.Add(S(CategoryClassicTv, "Name something you wouldn't want to do on a rope bridge.", false,
            ("Jump", 26), ("Lose Balance", 22), ("Run", 17), ("Swing It", 13), ("Drive", 7), ("Dance", 6), ("Look Down", 3)));
        list.Add(S(CategoryClassicTv, "Name something you'd see a lot of in California.", false,
            ("Beaches", 28), ("Palm Trees", 24), ("Sun", 11), ("Movie Stars", 11), ("Artists", 9), ("Cars", 6), ("Blondes", 6)));
        list.Add(S(CategoryClassicTv, "Name something that people put behind their ears.", false,
            ("Pen/Pencil", 50), ("Hair", 21), ("Glasses", 8), ("Perfume", 6), ("Earrings", 6), ("Cigarette", 2)));
        list.Add(S(CategoryFood, "Name something you might do after a bad restaurant experience.", false,
            ("Complain", 40), ("Get Sick", 18), ("Never Return", 14), ("Bad Tip", 13), ("Tell Friends", 8), ("Bad Review", 4)));
        list.Add(S(CategoryFood, "Name something from the Ocean that you'd never find on a restaurant menu.", false,
            ("Whale", 23), ("Sand/Rocks", 21), ("Star Fish", 17), ("Coral", 16), ("Sea Shells", 11), ("Sea Horse", 6)));
        list.Add(S(CategoryFood, "Name something people do at the dinner table, even though it's considered bad manners.", false,
            ("Burp", 41), ("Elbows On Table", 32), ("Talk With Full Mouth", 18), ("Eat With Hands", 3), ("Chew With Mouth Open", 3)));
        list.Add(S(CategoryFood, "Name a vegetable that has an unmistakable smell when cooking.", false,
            ("Onion", 29), ("Cabbage", 25), ("Broccoli", 21), ("Garlic", 11), ("Asparagus", 7), ("Corn", 5)));
        list.Add(S(CategoryFood, "Tell me the longest you've ever gone without eating.", false,
            ("24 Hours", 35), ("2 Days", 27), ("18 Hours", 7), ("10 Hours", 6), ("12 Hours", 6), ("20 Hours", 5), ("1 and a half days", 5)));
        list.Add(S(CategoryFood, "Besides blueberry name a kind of muffin people eat at breakfast.", false,
            ("Bran", 23), ("Banana", 22), ("Raisin", 18), ("Corn", 13), ("Chocolate Chip", 11), ("Apple", 8)));
        list.Add(S(CategoryFood, "Name a food that you rinse off of a dish immediately or it becomes hard as a rock.", false,
            ("Egg", 31), ("Cheese Sauce", 29), ("Pasta", 18), ("Mashed Potatoes", 12), ("Oatmeal/Cereal", 8)));
        list.Add(S(CategoryFood, "Name a specific food that someone with high cholesterol might give up.", false,
            ("Eggs", 36), ("Butter", 14), ("Bacon", 14), ("Fried Chicken", 12), ("Pizza", 11), ("French Fries", 10)));
        list.Add(S(CategoryFood, "Name a sign you might see posted in a restaurant.", false,
            ("No Smoking", 78), ("Restrooms", 7), ("Wait To Be Seated", 5), ("No Shirt No Service", 2), ("Not Resp. For Items", 2)));
        list.Add(S(CategoryFood, "Name something that a waitress on roller skates would say is her mortal enemy. (more specific than food/drinks).", false,
            ("Rocks", 32), ("Wet Floor", 26), ("Hot Coffee", 18), ("Cracks/Bumps", 13), ("Condiments/Dressing", 7)));
        list.Add(S(CategoryFood, "Name a food or drink that you smell outside a restaurant in the morning.", false,
            ("Bacon", 35), ("Coffee", 35), ("Eggs", 16), ("Bread", 5), ("Doughnut", 5)));
        list.Add(S(CategoryFood, "Name a comfort food that has cheese in/on it.", false,
            ("Pizza", 47), ("Mac And Cheese", 21), ("Grilled Cheese", 10), ("Nachos", 9), ("Crackers", 9)));
        list.Add(S(CategoryFood, "Name a specific food that you associate with the south.", false,
            ("Fried Chicken", 57), ("Grits", 15), ("Collard Greens", 9), ("BBQ Ribs", 8), ("Gumbo", 7), ("Cornbread", 4)));
        list.Add(S(CategoryFood, "Name something that might be on a toothpick inside a fancy drink.", false,
            ("Olive", 59), ("Cherry", 18), ("Umbrella", 7), ("Lemon", 6), ("Lime", 4)));
        list.Add(S(CategoryFood, "Name something grown-ups sleep with in order to feel secure.", false,
            ("Spouse", 39), ("Extra Pillows", 19), ("Stuffed Animal", 14), ("Blanket", 10), ("Night Light", 8), ("Gun", 3), ("Pet", 2)));
        list.Add(S(CategoryFood, "What do a lot of people eat on Christmas?", false,
            ("Turkey", 39), ("Ham", 31), ("Cookies", 13), ("Candy", 7), ("Fruitcake", 3)));
        list.Add(S(CategoryFood, "Name a place people have a holiday dinner.", false,
            ("Parent's House", 37), ("Own House", 29), ("Grandparents Home", 20), ("Table", 3), ("In Laws' House", 2), ("Restaurant", 2)));
        list.Add(S(CategoryFood, "At what place would you not want to be seated next to someone with an annoying laugh.", false,
            ("Movies", 38), ("Airplane", 27), ("Church", 13), ("Comedy Club", 8), ("Restaurant", 5), ("Bus", 5)));
        list.Add(S(CategoryFood, "Name something that could ruin a romantic dinner.", false,
            ("Passing Gas", 21), ("Fight", 19), ("Bad Food", 18), ("Phone Call", 16), ("Kids", 15), ("Getting Sick", 9)));
        list.Add(S(CategoryFood, "Name a food that comes in packs of six or more.", false,
            ("Hot Dogs", 16), ("Pudding", 16), ("Little Cereal Boxes", 14), ("Beer", 13), ("Soda", 11), ("Yogurt", 11), ("Eggs", 9)));
        list.Add(S(CategoryFood, "Name something that you would wear to a wedding in the desert.", false,
            ("Sandals", 35), ("Bathing Suit", 22), ("Sun Dress", 15), ("Sun Hat", 10), ("Shorts", 7), ("Sunscreen", 3)));
        list.Add(S(CategoryFood, "Name something you order at McDonald's that you'd never order at a fancy French restaurant.", false,
            ("Hamburger", 45), ("French Fries", 27), ("Chicken Nuggets", 10), ("Milkshake", 8), ("Filet O Fish", 5)));
        list.Add(S(CategoryFood, "Name a kitchen item that might be used to make lava on a volcano model.", false,
            ("Baking Soda", 32), ("Ketchup", 32), ("Jell O", 8), ("Water", 7), ("Soda", 5), ("Tomato Sauce", 5), ("Pudding", 4)));
        list.Add(S(CategoryFood, "Name a food you may find in someone's home garden.", false,
            ("Tomatoes", 34), ("Carrots", 33), ("Lettuce", 14), ("Corn", 8), ("Potatoes", 4), ("Cucumber", 4)));
        list.Add(S(CategoryWork, "Name an occupation that thinks their time is more important than yours.", false,
            ("Doctor", 47), ("Lawyer", 25), ("C.E.O.", 13), ("Banker", 6), ("Police Officer", 3)));
        list.Add(S(CategoryWork, "Name something most people bring with them when they go to work.", false,
            ("Lunch", 52), ("Briefcase", 14), ("Cell Phone", 12), ("Coffee", 8), ("Purse", 7), ("Money", 6)));
        list.Add(S(CategoryWork, "Name a job that you'd need a license to do.", false,
            ("Doctor", 33), ("Truck Driver", 17), ("Nurse", 12), ("Taxi Driver", 12), ("Bus Driver", 9), ("Electrician", 7), ("Teacher", 5)));
        list.Add(S(CategoryWork, "Besides president, name a political office people run for.", false,
            ("Governor", 32), ("Senator", 16), ("Congress", 15), ("Mayor", 14), ("Vice President", 12), ("Attorney General", 6), ("Secretary Of State", 5)));
        list.Add(S(CategoryWork, "Name something construction workers wear.", false,
            ("Hard Hat", 67), ("Tool Belt", 14), ("Boots", 8), ("Orange Vests", 4), ("Overalls", 4)));
        list.Add(S(CategoryWork, "Which type of professional would you least like to get into an argument with, because you'd never win?", false,
            ("Lawyer", 42), ("Boxer", 17), ("Politician", 16), ("Police", 14), ("Therapist", 4), ("Judge", 3)));
        list.Add(S(CategoryWork, "Name something a cowboy probably leaves at home for a job interview.", false,
            ("10 Gallon Hat", 39), ("Gun", 25), ("Horse", 24), ("Boots", 7), ("Rope", 3)));
        list.Add(S(CategoryWork, "Name something you'd hate to forget to do during a job interview?", false,
            ("Smile", 22), ("Talk/Answer Questions", 20), ("Say Thank You", 14), ("Introduce Yourself", 12), ("Bring Resume", 11), ("Shake Hands", 10), ("Ask About Salary", 9)));
        list.Add(S(CategoryWork, "Name a way people get to work in the morning.", false,
            ("Car", 44), ("Public Transportation", 20), ("Carpool", 15), ("Bike", 10), ("Walk", 5)));
        list.Add(S(CategoryWork, "Name a job that ends with the word \"guard.\"", false,
            ("Lifeguard", 34), ("Security Guard", 27), ("Bodyguard", 19), ("Prison Guard", 7), ("National Guard", 5), ("Crossing Guard", 4)));
        list.Add(S(CategoryWork, "Name something every professional boxer needs.", false,
            ("Gloves", 66), ("Trainer", 19), ("Mouth Guard", 3), ("Cup", 3), ("Stamina", 2), ("Speed", 2)));
        list.Add(S(CategoryWork, "Tell me an occupation in which it could be disastrous to fall asleep on the job.", false,
            ("Truck Driver", 43), ("Airplane Pilot", 28), ("Machinist", 10), ("Bus/Taxi Driver", 8), ("Security Guard", 6)));
        list.Add(S(CategoryWork, "Name something a boss might ask his secretary to remind him of.", false,
            ("Appointments", 54), ("Wife's Birthday", 21), ("Anniversary", 12), ("Calls", 8), ("Lunch", 5)));
        list.Add(S(CategoryWork, "Name a place where you might see lots of police officers.", false,
            ("Police Station", 42), ("Donut Shop", 18), ("Concert", 11), ("Riot", 8), ("Parade", 8), ("Crime Scene", 6)));
        list.Add(S(CategoryWork, "Name a job you would only do at night.", false,
            ("Night Watch", 48), ("Bartender", 16), ("Entertainer", 14), ("Janitor", 12), ("Bouncer", 7)));
        list.Add(S(CategoryWork, "Name a kind of pants you can't wear to work.", false,
            ("Jeans", 61), ("Sweats", 22), ("Leather", 6), ("Stretch Pants", 5), ("Pajama Pants", 3)));
        list.Add(S(CategoryWork, "Name something an employee might be scolded about that isn't directly related to job performance.", false,
            ("Attire", 38), ("Lateness", 21), ("Personal Calls", 15), ("Office Gossip", 11), ("Attitude/Behavior", 8), ("Hygiene", 3)));
        list.Add(S(CategoryWork, "Which bad work trait would be hard to detect while interviewing someone?", false,
            ("Laziness", 43), ("Lateness", 27), ("Lying", 11), ("Stealing", 5), ("Poor Attendance", 5)));
        list.Add(S(CategoryWork, "Name something a gardener might use on the job.", false,
            ("Lawn Mower", 42), ("Hoe", 26), ("Shovel", 8), ("Hose", 7), ("Rake", 6), ("Edger", 4)));
        list.Add(S(CategoryWork, "Name something for which a police officer might give you a ticket.", false,
            ("Speeding", 53), ("Parking", 28), ("Running Red light", 6), ("No Seatbelt", 4), ("Jaywalking", 3)));
        list.Add(S(CategoryWork, "Tell me a profession that works long hours.", false,
            ("Doctor", 38), ("Police", 17), ("Firefighter", 15), ("Lawyer", 12), ("Teachers", 11), ("Nurse", 7)));
        list.Add(S(CategoryTravel, "Name a popular New Year's resolution.", false,
            ("Lose Weight", 51), ("Quit Smoking", 20), ("Exercise", 9), ("Do Better In School", 6), ("Quit Drinking", 5), ("Be A Better Person", 4), ("Save Money", 3)));
        list.Add(S(CategoryTravel, "Name a popular Christmas candy.", false,
            ("Candy Cane", 69), ("Fudge", 8), ("Mints", 8), ("Peppermints", 4), ("Chocolate Santa", 4), ("Hard Candy", 4)));
        list.Add(S(CategoryTravel, "Name something you do on Christmas and your birthday.", false,
            ("Gifts", 41), ("Eat Sweets", 21), ("Party", 15), ("Time With Family", 13), ("Sing", 5)));
        list.Add(S(CategoryTravel, "Name a gift you might buy if you're a Secret Santa.", false,
            ("Candles", 19), ("Cookies/ Candy", 18), ("Clothes", 13), ("Toys", 12), ("Get Certificate", 12), ("Perfume", 10), ("Jewelry", 9)));
        list.Add(S(CategoryTravel, "Name an activity people do on Christmas eve.", false,
            ("Sing Carols", 29), ("Go To Church", 21), ("Party", 15), ("Eat", 9), ("Trim The Tree", 7), ("Visit Family", 6), ("Wrap Presents", 6)));
        list.Add(S(CategoryTravel, "Other than presents, what might you find under a Christmas tree?", false,
            ("Tree Skirt", 31), ("Fallen Ornaments", 21), ("Train", 20), ("Needles", 14), ("Pet", 11)));
        list.Add(S(CategoryTravel, "Name a Christmas show that is on TV every year.", false,
            ("Rudolph", 25), ("Christmas Story", 21), ("Charlie Brown", 15), ("Frosty", 12), ("Grinch", 11), ("A Wonderful Life", 10), ("Home Alone", 3)));
        list.Add(S(CategoryTravel, "Name Santa's biggest problem.", false,
            ("Weight", 31), ("Time", 23), ("Going Down Chimney", 18), ("Weather", 14), ("Not Enough Elves", 4), ("Naughty Kids", 4)));
        list.Add(S(CategoryTravel, "Name an item stores probably have a hard time selling after Christmas.", false,
            ("Trees", 37), ("Ornaments", 19), ("Toys", 11), ("Lights", 8), ("Wrapping Paper", 7), ("Christmas Cards", 4)));
        list.Add(S(CategoryTravel, "Which spooky Halloween character would you hate to run into in a dark alley?", false,
            ("Jason", 35), ("Dracula", 23), ("Ghost", 15), ("Witch", 6), ("Frankenstein", 6), ("Freddy Krueger", 6), ("Zombie", 5)));
        list.Add(S(CategoryTravel, "What complaints do people make about the Christmas holiday?", false,
            ("Expense", 27), ("Nosey/Pesky Relatives", 24), ("Traffic/Traveling", 20), ("Crowds", 13), ("Holiday Food", 10)));
        list.Add(S(CategoryTravel, "Why might you fly home for the holidays, instead of driving?", false,
            ("Faster", 55), ("Distance", 14), ("Avoid Traffic", 13), ("Road Conditions", 9), ("Gas Prices", 6)));
        list.Add(S(CategoryTravel, "Name a U.S. city where it snows a lot during the holidays.", false,
            ("Chicago", 39), ("New York", 21), ("Minneapolis", 20), ("Denver", 9), ("Buffalo", 3), ("Boston", 3), ("Detroit", 2)));
        list.Add(S(CategoryTravel, "Name something that might really annoy Santa when he comes to your house.", false,
            ("No Cookies", 34), ("Can't Use Chimney", 19), ("A Fire in Fireplace", 19), ("Children Awake", 5), ("A Dog", 3), ("Naughty Kids", 3)));
        list.Add(S(CategoryTravel, "Name something you know about the Easter bunny.", false,
            ("Carries Eggs", 45), ("Hops", 15), ("Some Don't Believe", 15), ("White", 15), ("Brings Candy", 6)));
        list.Add(S(CategoryTravel, "Name something a woman might take home from her best friend's wedding.", false,
            ("Bouquet", 60), ("Cake", 27), ("Man", 4), ("Photos", 3), ("Centerpiece", 3)));
        list.Add(S(CategoryTravel, "Name a sign you're at a really cheap birthday party.", false,
            ("No Cake", 22), ("No food", 17), ("No Decorations", 7), ("No favors", 6), ("No Presents", 5), ("No cards", 3)));
        list.Add(S(CategoryTravel, "Name something people decorate with in winter to get in the holiday spirit.", false,
            ("Lights", 43), ("Fake Snow", 26), ("Pine/Trees", 13), ("Tinsel/Garland", 7), ("Wreath/Mistletoe", 5), ("Candles", 4)));
        list.Add(S(CategoryKids, "Name something a really smart kid probably spends his summer doing.", false,
            ("Reading", 50), ("Study", 17), ("Summer School", 15), ("Working", 5), ("Camp", 5), ("Stay On Computer", 2)));
        list.Add(S(CategoryKids, "Name a way children submit their wishlists to Santa.", false,
            ("Mail", 72), ("Tell Parents", 8), ("Email", 6), ("Tell Santa", 4), ("Prayers", 2), ("Leave Under The Tree", 2)));
        list.Add(S(CategoryEveryday, "Name someone other than family and friends that you would confide in.", false,
            ("Pastor", 45), ("Teacher", 26), ("Doctor", 9), ("Co Worker", 7), ("Therapist", 5)));
        list.Add(S(CategoryKids, "Name something that young children memorize.", false,
            ("Alphabet", 62), ("Spell Their Name", 13), ("Phone Number", 8), ("Address", 4), ("Nursery Rhymes", 4), ("Pledge Of Allegiance", 3)));
        list.Add(S(CategoryEveryday, "Name something a person might do in order to stay attractive.", false,
            ("Plastic Surgery", 33), ("Exercise", 26), ("Wear Makeup", 14), ("Diet", 8), ("Use Botox", 6), ("Dye Hair", 4)));
        list.Add(S(CategoryKids, "Name something most parents have pictures of their child doing.", false,
            ("Bathing", 29), ("Playing", 25), ("Eating", 14), ("Smile/Laugh", 13), ("Sleeping", 13), ("Opening Presents", 4)));
        list.Add(S(CategoryEveryday, "Name a reason you may get a tattoo removed.", false,
            ("Ex's Name", 46), ("It's Ugly", 20), ("Got Old", 15), ("Occupation", 12), ("Faded", 7)));
        list.Add(S(CategoryEveryday, "Name a reason why you might skip lunch.", false,
            ("Not Hungry", 45), ("Too Busy", 16), ("On A Diet", 12), ("Work/Meeting", 10), ("Feeling Sick", 5)));
        list.Add(S(CategoryKids, "Name something parents always seem to be buying for their kids.", false,
            ("Clothes", 35), ("Shoes", 29), ("Toys", 22), ("School Supplies", 4), ("Candy", 2), ("Food", 2)));
        list.Add(S(CategoryEveryday, "Name a reason why a man might not want his wife to have a girl's night out.", false,
            ("Jealous", 57), ("Drinking", 21), ("No Dinner", 11), ("Has To Watch Kids", 3), ("Lonely", 3)));
        list.Add(S(CategoryEveryday, "When drawing a person, which specific part is the hardest to draw believably?", false,
            ("Nose", 37), ("Eyes", 23), ("Hands", 18), ("Hair", 8), ("Mouth", 5), ("Feet", 5)));
        list.Add(S(CategoryKids, "Name something that kids can use in a pool to help them float.", false,
            ("Raft", 32), ("Inner Tube", 19), ("Beach Ball", 14), ("Life Jacket", 14), ("Water Wings", 12), ("Noodle", 7)));
        list.Add(S(CategoryEveryday, "Name some reasons why teenagers want to get older?", false,
            ("Drive", 36), ("Drink", 33), ("Move Out", 12), ("Date", 6), ("Get A Job", 3), ("No Curfew", 3)));
        list.Add(S(CategoryEveryday, "Why might a person drink tea instead of coffee?", false,
            ("Less Caffeine", 52), ("Taste", 21), ("Healthier", 10), ("Have A Cold", 8), ("They're English", 5)));
        list.Add(S(CategoryKids, "Name a downside to being the youngest child in the big family.", false,
            ("Hand Me Down Clothes", 61), ("Treated Like A Baby", 18), ("Picked On", 7), ("No Respect", 5), ("Lack Of Attention", 4)));
        list.Add(S(CategoryEveryday, "Name something pregnant women do a lot of when they're in Labor.", false,
            ("Scream", 49), ("Breathe", 19), ("Cry", 15), ("Sweat", 7), ("Clench Hands", 5), ("Curse", 4)));
        list.Add(S(CategoryKids, "Name something an underage teen needs their parents' permission to do.", false,
            ("Drive", 39), ("Go Out", 28), ("Date", 11), ("Stay Out Late", 7), ("Move Out", 4), ("Get A Tattoo", 3), ("Get Married", 3)));
        list.Add(S(CategoryEveryday, "Name a type of service person who you never know how much to tip.", false,
            ("Server", 58), ("Valet service", 13), ("Hairdresser", 12), ("Taxi driver", 7), ("Bartender", 5), ("Bellhop", 4)));
        list.Add(S(CategoryEveryday, "Name something a person might reach for at the dinner table.", false,
            ("Salt And Pepper", 43), ("Glass", 15), ("Silverware", 14), ("Bread", 9), ("Napkins", 8), ("Butter", 6), ("Food", 5)));
        list.Add(S(CategoryKids, "Instead of get a job, name something a person might do after college.", false,
            ("Travel", 35), ("Get Married", 33), ("Go Back To School", 12), ("Move Back Home", 8), ("Party", 5), ("Join The Military", 3)));
        list.Add(S(CategoryKids, "Name something your parents look for in your date, although you may not.", false,
            ("Money", 33), ("Social Graces", 22), ("Good Job", 19), ("Appearance", 13), ("Maturity", 6), ("Well Dressed", 3), ("Education", 3)));
        list.Add(S(CategoryKids, "Name something a kid passes out to all of his classmates.", false,
            ("Sweets", 45), ("Valentines", 18), ("Notes", 11), ("Schoolwork", 10), ("Germs", 5), ("Invitations", 4)));
        list.Add(S(CategoryKids, "What might a kid get in trouble for writing on?", false,
            ("Wall", 51), ("School Desk", 30), ("Clothes", 6), ("Skin", 3), ("Car", 3)));
        list.Add(S(CategoryEveryday, "Tell me a reason why a person might be awake at 3am.", false,
            ("Insomnia", 34), ("Working", 29), ("Sick", 13), ("New Baby", 8), ("Studying", 6), ("Nightmare", 4), ("Use Bathroom", 3)));
        list.Add(S(CategoryEveryday, "Tell me a reason you like to shop on line?", false,
            ("Easy", 35), ("Cheaper", 27), ("No lines", 18), ("Faster", 10), ("Stay At Home", 6)));
        list.Add(S(CategoryKids, "Name something associated with the cartoon show \"the jetsons.\"", false,
            ("Astro", 30), ("Elroy", 20), ("Spaceships", 19), ("Future", 9), ("Technology", 8), ("Epp Opp Ork Ah Ah", 8)));
        list.Add(S(CategoryKids, "What's the first thing new parents buy after finding out they're having a baby?", false,
            ("Crib", 48), ("Clothes", 30), ("Diapers", 10), ("Stroller", 4), ("Bottles", 3), ("Car Seat", 3)));
        list.Add(S(CategoryKids, "Name something kids look forward to.", false,
            ("Vacation", 41), ("Christmas", 29), ("Birthday", 13), ("Gifts", 5), ("Recess", 5)));
        list.Add(S(CategoryEveryday, "Other than your family members, from whom would you accept criticism?", false,
            ("Friends", 40), ("Boss", 28), ("Teacher", 17), ("Doctor", 4), ("Partner", 4), ("Clergy", 3)));
        list.Add(S(CategoryEveryday, "Name a reason a game show host might get fired.", false,
            ("Cursing", 30), ("Intoxicated", 25), ("Rude", 19), ("Cheating", 15), ("Not Funny", 8)));
        list.Add(S(CategoryEveryday, "Name a reason why someone's voice might sound funny.", false,
            ("Illness", 63), ("Helium", 11), ("Puberty", 9), ("Drunk", 7), ("Accent", 6), ("Just Woke Up", 4)));
        list.Add(S(CategoryKids, "Name a punishment that a misbehaving kid might get at school.", false,
            ("Detention", 51), ("Stand In Corner", 26), ("Suspension", 9), ("Write Lines", 6), ("Principal's Office", 4), ("No Recess", 3)));
        list.Add(S(CategoryEveryday, "Name a reason why a person would say they had a horrible cab driver.", false,
            ("Got Lost", 27), ("Too Fast", 25), ("Accident", 21), ("Too Slow", 9), ("Expensive", 7), ("Smelly", 5)));
        list.Add(S(CategoryKids, "Name a feature you have in your car that a mother might like to have on her baby's stroller.", false,
            ("Radio", 37), ("Stereo", 21), ("Motor", 11), ("Horn", 9), ("Power Steering", 7), ("Cruise Control", 6)));
        list.Add(S(CategoryEveryday, "Name something that makes an otherwise average person seem very attractive.", false,
            ("Make Up", 26), ("Nice Haircut", 23), ("Great Smile", 13), ("Personality", 12), ("Clothes", 8), ("Money", 7), ("Alcohol", 6)));
        list.Add(S(CategoryKids, "Name something naughty that a grandpa might secretly let his grandson get away with.", false,
            ("Looking At girls", 26), ("Sipping Beer", 22), ("Eating Sweets", 21), ("Staying Up Late", 20), ("Bad Language", 8)));
        list.Add(S(CategoryAdultsOnly, "Name a piece of information that most people list in their personal ads.", true,
            ("Age", 46), ("Name", 22), ("Phone Number", 10), ("Sex", 9), ("Status", 4), ("Height", 3)));
        list.Add(S(CategoryRelationships, "Name something many people would love to live next to.", false,
            ("Swimming Area", 52), ("Park", 16), ("Shopping District", 15), ("Bar", 6), ("Celebrity's Home", 5), ("School", 3)));
        list.Add(S(CategoryRelationships, "Something you'd hate for your date to be allergic to.", false,
            ("Flowers", 26), ("Perfume/Cologne", 22), ("Me", 10), ("Dinner", 10), ("Chocolates", 10), ("Kissing", 5), ("Alcohol", 4)));
        list.Add(S(CategoryRelationships, "Name something specific your partner did early in your relationship that you wish they still did now?", false,
            ("Kiss", 27), ("Open Doors", 23), ("Buy Flowers", 19), ("Hug", 7), ("Hold Hands", 5), ("Cook", 4), ("Cuddle", 4)));
        list.Add(S(CategoryRelationships, "Name something specific a woman looks at when she first meets a man on a blind date.", false,
            ("Eyes", 73), ("Shoes", 9), ("Smile", 4), ("Muscles", 3), ("Wallet", 3), ("Clothes", 3), ("Butt", 2)));
        list.Add(S(CategoryRelationships, "Name something a man might do in the beginning of a relationship that he won't do after about a year.", false,
            ("Buy Flowers", 47), ("Open Doors", 29), ("Kiss", 9), ("Hold Hands", 7), ("Be Nice", 5)));
        list.Add(S(CategoryRelationships, "Name something you'd be turned off to hear your date bragging about.", false,
            ("Their Wealth", 38), ("Their Conquests", 34), ("Their Looks", 10), ("Their Job", 5), ("Their Education", 3), ("Their Car", 3)));
        list.Add(S(CategoryRelationships, "If a husband found out that his wife had a bad day at work, name something he might do to make her feel better.", false,
            ("Cook Dinner", 48), ("Give A Massage", 17), ("Giver Her Flowers", 16), ("Prepare A Bath", 8), ("Take Her Out", 4), ("Comfort Her", 4)));
        list.Add(S(CategoryRelationships, "Complete this sentence. I'd never date someone who had bad ___________ .", false,
            ("Breath", 42), ("Hair", 27), ("Manners", 12), ("Attitude", 8), ("Hygiene", 5), ("Credit", 4)));
        list.Add(S(CategorySports, "Name something a baseball umpire might keep in his locker.", false,
            ("Facemask", 45), ("Baseball", 16), ("Cap", 9), ("Cup", 9), ("Chest Protection", 7), ("Tobacco", 5)));
        list.Add(S(CategorySports, "Name a way people choose the lottery numbers they play.", false,
            ("Birthdates", 74), ("Quick Pick", 10), ("Social Security", 4), ("Random", 4), ("Dreams", 2)));
        list.Add(S(CategorySports, "Name a sport whose athletes wear hats.", false,
            ("Baseball", 45), ("Golf", 30), ("Tennis", 12), ("Swimming", 8), ("Skiing", 3)));
        list.Add(S(CategorySports, "Name a sport that might be played at a family reunion.", false,
            ("Football", 54), ("Baseball", 21), ("Horseshoes", 8), ("Frisbee", 7), ("Basketball", 6)));
        list.Add(S(CategorySports, "Name something an auto racer hopes won't happen to him during a race.", false,
            ("Crash", 62), ("Engine Trouble", 12), ("Runs Out Of Gas", 10), ("Flat Tire", 10), ("Die", 6)));
        list.Add(S(CategorySports, "Name a position played in baseball game.", false,
            ("Pitcher", 27), ("Catcher", 24), ("Shortstop", 20), ("First Base", 10), ("Batter", 9), ("Outfield", 7)));
        list.Add(S(CategorySports, "Name the age girls stop playing with dolls.", false,
            ("12", 36), ("13", 19), ("10", 16), ("9", 8), ("11", 8), ("8", 6), ("14", 5)));
        list.Add(S(CategorySports, "Name a TV gameshow you think you have a good chance of winning.", false,
            ("Family Feud", 38), ("Wheel Of Fortune", 30), ("Price Is Right", 15), ("Millionaire", 5), ("Lingo", 4), ("Jeopardy!", 3), ("Deal Or No Deal", 3)));
        list.Add(S(CategorySports, "Name a sport where you might see a lot of athletes.", false,
            ("Football", 61), ("Basketball", 14), ("Baseball", 11), ("Soccer", 10), ("Hockey", 2)));
        list.Add(S(CategorySports, "Name a sport in which the announcers get as excited as the fans.", false,
            ("Football", 52), ("Baseball", 13), ("Hockey", 12), ("Basketball", 11), ("Soccer", 8), ("Boxing", 4)));
        list.Add(S(CategorySports, "Name something a pro athlete might do to prepare for a game.", false,
            ("Stretch", 42), ("Warm Up", 35), ("Meditate", 9), ("Eat Well", 4), ("Plenty Of Sleep", 4)));
        list.Add(S(CategorySports, "Name a company that makes sport utility vehicles.", false,
            ("Ford", 62), ("Chevrolet", 10), ("Chrysler", 5), ("Dodge", 5), ("Gm", 4), ("Toyota", 4), ("Jeep", 3)));
        list.Add(S(CategoryTravel, "Name a city with a lot of pollution.", false,
            ("Los Angeles", 59), ("New York", 19), ("St. Louis", 9), ("Cleveland", 5), ("Chicago", 3), ("Detroit", 3), ("Houston", 2)));
        list.Add(S(CategoryTravel, "Tell me a street name found in almost every big city.", false,
            ("Main", 64), ("Elm", 15), ("First", 5), ("Martin Luther King", 5), ("Broadway", 5), ("Washington", 3)));
        list.Add(S(CategoryTravel, "Name something you try to avoid getting sand in while at the beach.", false,
            ("Shoes", 30), ("Car", 22), ("Hair", 15), ("Bathing Suit", 14), ("Food", 11), ("Eyes", 7)));
        list.Add(S(CategoryTravel, "Name something the sign outside a Hotel might tell you.", false,
            ("Vacancy", 46), ("Nightly Rate", 18), ("Hotel's Name", 11), ("No Smoking", 6), ("Cable TV", 6)));
        list.Add(S(CategoryTravel, "Tell me something at a beach that begins with \"s.\"?", false,
            ("Sand", 36), ("Sun", 23), ("Seashore", 14), ("Sunscreen", 8), ("Surfers", 6), ("Shells", 4), ("Sandals", 3)));
        list.Add(S(CategoryTravel, "Name a U.S. city that begins with the letter \"b\".", false,
            ("Boston", 48), ("Baltimore", 31), ("Birmingham", 7), ("Boise", 3), ("Brooklyn", 3), ("Buffalo", 2)));
        list.Add(S(CategoryTravel, "Name a city in Florida.", false,
            ("Miami", 30), ("Orlando", 27), ("Jacksonville", 18), ("Tampa Bay", 14), ("Daytona Beach", 12), ("Tallahassee", 9), ("Key West", 6)));
        list.Add(S(CategoryTravel, "Besides a camera, what should you pack for a trip to the rainforest?", false,
            ("Umbrella", 31), ("Rain Coat", 20), ("Bug Spray", 16), ("Food/Water", 15), ("Hat", 6), ("Binoculars", 5)));
        list.Add(S(CategoryTravel, "Name something you might stop to do when driving across the country.", false,
            ("Eat", 27), ("Rest Stop", 24), ("Fill Up Gas", 21), ("Ask Directions", 12), ("Take Pictures", 12)));
        list.Add(S(CategoryFunny, "If you were going to be a contestant on Jeopardy!, name a specific subject area you'd want to memorize beforehand.", false,
            ("History", 46), ("Geography", 24), ("Movies", 11), ("Current Events", 10), ("The Bible", 3)));
        list.Add(S(CategoryFunny, "If your cat learned to speak, name something it would ask for.", false,
            ("Food/Milk", 43), ("Pets/Scratches", 25), ("Clean Litterbox", 10), ("Catnip", 7), ("Attention", 4)));
        list.Add(S(CategoryFunny, "If you got stuck in the desert, what would you want to have with you?", false,
            ("Water", 58), ("Food", 17), ("A Cell Phone", 16), ("A Camel", 3), ("A Friend", 3)));
        list.Add(S(CategoryFunny, "If you were looking to get thrown out of army boot camp, name something specific you might refuse to do.", false,
            ("Wake Up Early", 29), ("Do Exercises", 28), ("Follow Orders", 14), ("Make Bed", 10), ("March", 9), ("Salute", 4)));
        list.Add(S(CategoryFunny, "If you were stranded on a tropical island, name something you might have to eat.", false,
            ("Coconuts", 35), ("Seafood", 19), ("Bananas", 14), ("Pineapples", 12), ("Bugs", 7), ("Berries", 6)));
        list.Add(S(CategoryFunny, "If you're a parent, name something you take into account when moving.", false,
            ("Schools", 47), ("Yard", 23), ("Bedrooms/Bathrooms", 13), ("Neighborhood/kids", 10), ("Near Playground", 4)));
        list.Add(S(CategoryFunny, "What would you do in a job interview that would guarantee you don't get the job.", false,
            ("Chew Gum/Candy", 28), ("Lie", 20), ("Pass Gas", 20), ("Swear", 11), ("Smoke", 9), ("Sleep", 5), ("Arrive Late", 4)));
        list.Add(S(CategoryFunny, "If you were turned into a bird, name something you'd have to learn how to do.", false,
            ("Fly", 86), ("Build A Nest", 5), ("Eat Worms", 4), ("Sing", 2), ("Avoid Cats", 2)));
        list.Add(S(CategoryFunny, "If you asked a six-year-old, name something they'd tell you about the Moon.", false,
            ("Made Of Cheese", 48), ("Man Lives In It", 17), ("Round", 10), ("Astronauts Landed", 10), ("Big", 7), ("Bright", 5), ("Far Away", 3)));
        list.Add(S(CategoryFunny, "If you were turned into a dolphin, name something you'd have to learn how to do.", false,
            ("Swim", 41), ("Breathe/Blow Hole", 17), ("Jump High", 14), ("Catch Fish", 12), ("Balance Ball On Nose", 9), ("Speak Dolphin", 5)));
        list.Add(S(CategoryAdultsOnly, "Name something you dreaded talking to your parents about as a teen, and still do?", true,
            ("Birds And The Bees", 50), ("Drinking", 15), ("Relationships", 14), ("Money", 12), ("Smoking", 3), ("Politics", 3)));
        list.Add(S(CategoryPopCulture, "Name an actor who often plays a \"bad guy\".", false,
            ("Jack Nicholson", 27), ("Al Pacino", 19), ("Clint Eastwood", 15), ("Robert De Niro", 13), ("Christopher Walken", 10), ("Dennis Hopper", 9)));
        list.Add(S(CategoryPopCulture, "Name a movie based on a TV show or skit.", false,
            ("Charlie's Angels", 21), ("Bewitched", 16), ("Wayne's World", 15), ("Duke's of Hazzard", 14), ("Brady Bunch", 13), ("Starsky And Hutch", 7), ("Blues Brothers", 6)));
        list.Add(S(CategoryPopCulture, "Name a type of band.", false,
            ("Rock And Roll", 45), ("Rubber", 24), ("Wedding", 11), ("Jazz", 8), ("Country", 2), ("Mariachi", 2)));
        list.Add(S(CategoryPopCulture, "Name a specific way that you wish your life were like a Hollywood movie.", false,
            ("Have Lots Of Money", 44), ("Find True Love", 22), ("Live In Nice House", 20), ("Lots Of drama", 9), ("Happy Ending", 4)));
        list.Add(S(CategoryPopCulture, "Name Something A Woman Might Wish Her Husband Had More Of.", false,
            ("Money", 41), ("Hair", 28), ("Time", 7), ("Muscles", 5), ("Love", 5), ("Energy", 3), ("Patience", 3)));
        list.Add(S(CategoryPopCulture, "Tell me something that every country singer needs.", false,
            ("Guitar", 51), ("Cowboy Hat", 22), ("Great Voice", 14), ("Boots", 6), ("Accent/Twang", 4), ("Sad Song", 3)));
        list.Add(S(CategoryPopCulture, "Name a musical instrument made out of wood.", false,
            ("Guitar", 30), ("Violin", 26), ("Flute/Pipe", 18), ("Clarinet", 8), ("Oboe", 5)));
        list.Add(S(CategoryPopCulture, "Name something you dread having done while at your dentist appointment.", false,
            ("Filling", 49), ("Root Canal", 25), ("Teeth Pulled", 9), ("Teeth Cleaned", 6), ("Teeth Flossed", 4), ("Shot", 4)));
        list.Add(S(CategoryPopCulture, "What can you find out about person by reading their bumper stickers?", false,
            ("Religion", 37), ("Politics", 15), ("Sense Of Humor", 13), ("Age", 12), ("If They Have Kids", 9), ("Male/ Female", 9), ("Where They Live", 3)));
        list.Add(S(CategoryPopCulture, "Name a U.S. city that starts with the letter \"p\".", false,
            ("Pittsburgh", 40), ("Philadelphia", 23), ("Portland", 9), ("Phoenix", 8), ("Pasadena", 4), ("Pomona", 4), ("Park City", 4)));
        list.Add(S(CategoryPopCulture, "Name a television star who has successfully transitioned into feature films.", false,
            ("George Clooney", 21), ("Will Smith", 17), ("Tom Hanks", 16), ("Robin Williams", 14), ("Jennifer Aniston", 13), ("John Travolta", 11)));
        list.Add(S(CategoryPopCulture, "Name something a Boy Scout wouldn't need to start a fire, but you do.", false,
            ("Matches", 46), ("Lighter", 25), ("Gasoline", 12), ("Kindling", 11), ("Newspaper", 4)));
        list.Add(S(CategoryPopCulture, "Name a celebrity who is often photographed off-screen with children.", false,
            ("Angelina Jolie", 42), ("Madonna", 19), ("Rosie O'Donnell", 11), ("Will Smith", 8), ("Oprah Winfrey", 7), ("Brad Pitt", 7), ("Jerry Lewis", 6)));
        list.Add(S(CategoryAdultsOnly, "Tell me a place you would dread being when your laxative kicks in?", true,
            ("Work", 40), ("Church", 21), ("School", 10), ("Car", 9), ("Movies", 9), ("Airplane", 5), ("Pool", 4)));
        list.Add(S(CategoryPopCulture, "Tell me a woman's name that starts with the letter \"j\"?", false,
            ("Jennifer", 27), ("Janet", 20), ("Jane", 19), ("Joanne", 12), ("Judy", 5), ("Jamie", 5), ("Jackie", 5)));
        list.Add(S(CategoryPopCulture, "Besides utensils, name something that's already on the restaurant table when you sit down.", false,
            ("Napkins", 46), ("Salt And Pepper", 19), ("Menu", 11), ("Glass", 8), ("Table Cloth", 5), ("Ketchup", 4)));
        list.Add(S(CategoryPopCulture, "Name something that it's hard to do while listening to music.", false,
            ("Read", 30), ("Have A Conversation", 27), ("Watch TV", 18), ("Study", 11), ("Fall Asleep", 7), ("Concentrate", 3)));
        list.Add(S(CategoryPopCulture, "Name something a celebrity hopes won't happen while on stage to accept an award.", false,
            ("Fall", 43), ("Forget Speech", 22), ("Lose Voice", 11), ("Faint", 6), ("Cry", 4), ("Drop Award", 3)));
        list.Add(S(CategoryPopCulture, "Name a kid's movie that most adults have seen too.", false,
            ("Shrek", 23), ("Toy Story", 22), ("Lion King", 20), ("ET", 10), ("Bambi", 9), ("Cinderella", 8), ("Finding Nemo", 6)));
        list.Add(S(CategoryPopCulture, "What might you find inside a book that tells you it was meant for children?", false,
            ("Pictures", 65), ("Animal Characters", 11), ("Princess", 7), ("Once Upon A Time", 4), ("Pop Up Pages", 4), ("Small Words", 3)));
        list.Add(S(CategoryPopCulture, "Name an actor or actress who commands a high salary to be in a film.", false,
            ("Tom Cruise", 24), ("Jim Carrey", 17), ("Brad Pitt", 16), ("Julia Roberts", 14), ("Tom Hanks", 11), ("Denzel Washington", 11), ("Will Smith", 7)));
        list.Add(S(CategoryPopCulture, "Name something a celebrity might go on a talk show to promote.", false,
            ("Movie", 39), ("Album", 21), ("TV Show", 14), ("Book", 12), ("Charity", 9), ("Clothes", 5)));
        list.Add(S(CategoryPopCulture, "Name something karaoke singers use for help, but a real singer shouldn't need.", false,
            ("Lyrics", 55), ("Alcohol", 15), ("Microphone", 9), ("Music", 8), ("Backup Vocals", 4)));
        list.Add(S(CategoryPopCulture, "Tell me something you would see in a blues brothers movie.", false,
            ("Sunglasses", 38), ("Dancing", 16), ("Hats", 15), ("Musical Instruments", 13), ("Black Suits", 12)));
        list.Add(S(CategoryPopCulture, "Name a movie that has become a \"cult classic\".", false,
            ("Rocky Horror", 31), ("Pulp Fiction", 20), ("A Clockwork Orange", 15), ("Breakfast Club", 12), ("Napoleon Dynamite", 11), ("Blair Witch Project", 6)));
        list.Add(S(CategoryPopCulture, "Tell me the age that kids probably start using naughty language with their friends.", false,
            ("10", 29), ("12", 23), ("8", 15), ("13", 12), ("11", 6), ("14", 4), ("9", 3)));
        list.Add(S(CategoryPopCulture, "Name something that might hurt after you attend a rock concert.", false,
            ("Head", 41), ("Throat", 16), ("Feet", 15), ("Neck", 10), ("Back", 4), ("Ears", 4)));
        list.Add(S(CategoryPopCulture, "Name a movie star you would invite for Thanksgiving dinner.", false,
            ("Brad Pitt", 29), ("Tom Hanks", 13), ("Julia Roberts", 13), ("Jennifer Aniston", 13), ("Denzel Washington", 10), ("Sean Penn", 9), ("Reese Witherspoon", 6)));
        list.Add(S(CategoryPopCulture, "At a rock concert, name something people do when a song is over.", false,
            ("Clap", 47), ("Scream", 29), ("Go Home", 12), ("Call For Encore", 6), ("Sit Down", 4)));
        list.Add(S(CategoryPopCulture, "Which Olympic sport would be most fun to watch live?", false,
            ("Swimming", 39), ("Gymnastics", 21), ("Basketball", 15), ("Hockey", 9), ("Track", 8), ("Ice Skating", 5)));
        list.Add(S(CategoryPopCulture, "In the movies, name a specific place a damsel in distress might get trapped or face danger.", false,
            ("Train Tracks", 24), ("Tower", 20), ("Castle", 19), ("A Dark Alley", 10), ("Basement", 7), ("Car", 7), ("Elevator", 7)));
        list.Add(S(CategoryPopCulture, "Name something that spies in movies always carry.", false,
            ("Weapon", 34), ("Binoculars", 20), ("Camera", 18), ("Phone", 9), ("Magnifying Glass", 8), ("Briefcase", 4), ("Flashlight", 4)));
        list.Add(S(CategoryKids, "Name an animal that can live in the cold.", false,
            ("Polar Bear", 62), ("Penguin", 22), ("Seal", 5), ("Wolf", 4), ("Walrus", 2)));
        list.Add(S(CategoryEveryday, "Name something people take lots of photos of during a vacation. Be specific.", false,
            ("Themselves", 42), ("Oceans", 24), ("Tall Buildings", 11), ("Landmarks", 7), ("Trees", 4)));
        list.Add(S(CategoryKids, "If \"American idol\" had an animal competition, which animal would have the best chances?", false,
            ("Dog", 30), ("Bird", 24), ("Monkey", 23), ("Cat", 11), ("Lion", 5), ("Cow", 4)));
        list.Add(S(CategoryKids, "How can you tell that a dog is still a puppy?", false,
            ("Small", 29), ("Energetic", 24), ("Chews", 18), ("Big paws", 11), ("Puppy's bark", 9), ("Not house trained", 6)));
        list.Add(S(CategoryEveryday, "Name a movie featuring a horse.", false,
            ("Black Beauty", 22), ("Seabiscuit", 20), ("Black Stallion", 17), ("Horse Whisperer", 12), ("Dreamer", 11), ("National Velvet", 9), ("My Friend Flicka", 5)));
        list.Add(S(CategoryKids, "Name a slender animal that wouldn't make a very good piggy bank.", false,
            ("Snake", 35), ("Giraffe", 33), ("Cat", 14), ("Deer", 5), ("Pony", 5), ("Lizard", 3), ("Monkey", 3)));
        list.Add(S(CategoryEveryday, "While vacationing, what might a cheapskate buy as souvenirs for her friends?", false,
            ("Postcard", 32), ("Keychain", 28), ("T Shirt", 10), ("Magnet", 9), ("Shot Glass", 9), ("Pen", 4), ("Mug", 4)));
        list.Add(S(CategoryKids, "Name something people do when they've lost a pet.", false,
            ("Post Signs", 33), ("Look For Him", 28), ("Be Sad/Cry", 27), ("Call Humane Society", 5), ("Call Police", 4), ("Place An Ad", 3)));
        list.Add(S(CategoryAdultsOnly, "Name something you'd be shocked to see a celebrity wear on the red carpet.", true,
            ("Jeans", 38), ("Bikini", 19), ("Birthday Suit", 14), ("Shorts", 7), ("Underwear", 5), ("Sweats", 4), ("Sneakers", 4)));
        list.Add(S(CategoryEveryday, "Tell me a noise that birds make.", false,
            ("Chirp/Cheep", 38), ("Tweet", 30), ("Caw Caw", 14), ("Squawk", 6), ("Cluck", 5)));
        list.Add(S(CategoryKids, "Name a sign that you might be turning into a dog.", false,
            ("Barking", 51), ("Grow A Tail", 14), ("Growing Fur", 12), ("Need To Scratch", 7), ("Fetch", 6), ("Floppy Ears", 2)));
        list.Add(S(CategoryKids, "Name a furry critter that kids keep in aquariums as pets.", false,
            ("Hamster", 37), ("Gerbil", 26), ("Mouse", 11), ("Rabbit", 10), ("Ferret", 5), ("Guinea Pig", 5), ("Tarantula", 4)));
        list.Add(S(CategoryEveryday, "Name a sound that causes dogs to bark.", false,
            ("Siren", 23), ("Doorbell", 20), ("Passing Car", 18), ("Whistle", 17), ("Cat's Meow", 14), ("Other Dogs", 5)));
        list.Add(S(CategoryEveryday, "Name something you put on a Chicago style hotdog.", false,
            ("Mustard", 32), ("Relish", 18), ("Onion", 16), ("Tomato", 14), ("Sauerkraut", 8), ("Cheese", 6)));
        list.Add(S(CategoryKids, "Name a type of pet that people rarely take out of their house.", false,
            ("Cat", 28), ("Snake", 24), ("Bird", 19), ("Fish", 15), ("Hamster/Gerbil", 8), ("Lizard", 3)));
        list.Add(S(CategoryKids, "Name an animal that's usually not dangerous, but many people are afraid to touch.", false,
            ("Dog", 45), ("Snake", 36), ("Skunk", 6), ("Frog", 5), ("Mouse", 5)));
        list.Add(S(CategoryKids, "Real or fictional, name a famous cowboy.", false,
            ("John Wayne", 39), ("Roy Rogers", 18), ("Billy The Kid", 12), ("Lone Ranger", 10), ("Woody", 9)));
        list.Add(S(CategoryEveryday, "Name a good place to spend the day when it's raining outside.", false,
            ("Home", 37), ("Movie Theatre", 28), ("Mall", 17), ("Library", 11), ("Museum", 3), ("Gym", 3)));
        list.Add(S(CategoryEveryday, "Other than clothing store, name a type of business you find in a mall.", false,
            ("Restaurant", 49), ("Shoe Store", 25), ("Jewelry", 11), ("Cell Phone", 5), ("Music Store", 4), ("Pet Store", 4)));
        list.Add(S(CategoryEveryday, "Name something you might accidentally leave in a department store fitting room.", false,
            ("Purse", 51), ("Clothes", 25), ("Hat", 9), ("Keys", 6), ("Hangers", 5), ("Shopping Bags", 3)));
        list.Add(S(CategoryEveryday, "Name something some women spend a lot of money on, just to look good.", false,
            ("Makeup", 47), ("Hair", 24), ("Clothes", 12), ("Nails", 5), ("Plastic Surgery", 3), ("Gym", 2)));
        list.Add(S(CategoryEveryday, "What might a financial expert tell you to put your money into?", false,
            ("Stocks", 39), ("Savings Account", 27), ("CD", 10), ("Bonds", 9), ("IRA", 9), ("401K", 4)));
        list.Add(S(CategoryEveryday, "Name a product door-to-door salesman used to sell.", false,
            ("Vacuum Cleaner", 46), ("Cosmetics", 28), ("Encyclopedia", 11), ("Bible", 5), ("Knives", 4)));
        list.Add(S(CategoryEveryday, "Name something you buy to save money in the long run.", false,
            ("Economical Car", 36), ("House/Improvement", 26), ("Stocks/Savings Plan", 15), ("Washer/Appliance", 9), ("Insurance", 6), ("Groceries", 5)));
        list.Add(S(CategoryEveryday, "Name a product people use on their hair.", false,
            ("Shampoo", 62), ("Hair Spray", 13), ("Gel", 8), ("Conditioner", 7), ("Color", 6), ("Oil Sheen", 3)));
        list.Add(S(CategoryEveryday, "Name something you might see in a beauty shop.", false,
            ("Hair Dryer", 39), ("Scissors", 26), ("Make Up", 14), ("Salon Chairs", 8), ("Shampoo", 5), ("Women", 3)));
        list.Add(S(CategoryEveryday, "Name a magazine teenagers buy.", false,
            ("Seventeen", 37), ("Teen", 26), ("Tiger Beat", 17), ("Teen People", 8), ("Cosmogirl", 7)));
        list.Add(S(CategoryEveryday, "In the store, name a product that you might choose because it's soft.", false,
            ("Toilet Paper", 35), ("Bread", 23), ("Pillow", 17), ("Blanket", 14), ("Towel", 4), ("Shirt", 3)));
        list.Add(S(CategoryEveryday, "Name something you buy to go with a guitar.", false,
            ("Pick", 32), ("Case", 28), ("Strings", 18), ("Amp", 16), ("Sheet Music", 6)));
        list.Add(S(CategoryEveryday, "Name something a commercial hints that will happen if you buy the product advertised?", false,
            ("Lose Weight", 40), ("Get Rich", 17), ("Attract A Mate", 14), ("Look Younger", 12), ("Grow Hair", 8), ("Become Happier", 3)));
        list.Add(S(CategoryEveryday, "Name a term you'd use for someone who has a lot of money.", false,
            ("Rich", 43), ("Wealthy", 17), ("Millionaire", 12), ("Loaded", 8), ("Filthy Rich", 5), ("High Roller", 4), ("Billionaire", 4)));
        list.Add(S(CategoryEveryday, "Name a hidden cost when buying a car.", false,
            ("Title", 38), ("Interest", 22), ("Tax", 20), ("Air Conditioner", 8), ("Stereo", 7)));
        list.Add(S(CategoryEveryday, "Name something grocery stores keep in a glass case.", false,
            ("Milk", 27), ("Cigarettes", 20), ("Meat", 17), ("Ice Cream", 16), ("Alcohol", 8), ("Flowers", 7)));
        list.Add(S(CategoryEveryday, "Name something people don't want to do in front of somebody they're dating, until they get serious.", false,
            ("Pass Gas", 60), ("Show Affection", 13), ("Eat", 9), ("Undress", 9), ("Use The Restroom", 4)));
        list.Add(S(CategoryEveryday, "Name something specific a guy might take with him to the gym.", false,
            ("Towel", 54), ("Gym Bag", 10), ("Tennis Shoes", 8), ("Deodorant", 6), ("Change Of Clothes", 4), ("Weights", 4)));
        list.Add(S(CategoryEveryday, "Name a place on your body that you can't scratch when it itches.", false,
            ("Back", 44), ("Bottom", 24), ("Foot", 13), ("Throat", 10), ("Eyes", 8)));
        list.Add(S(CategoryEveryday, "When you have a headache, name something it hurts to do.", false,
            ("Talk/Yell", 36), ("Think", 32), ("Laugh", 10), ("Bend Over", 7), ("Cough", 5), ("Look At Light", 5)));
        list.Add(S(CategoryAdultsOnly, "Name a body part that gets clothed in winter, but stays naked all summer.", true,
            ("Hands", 20), ("Legs", 20), ("Forearms", 17), ("Head", 17), ("Neck", 17), ("Feet", 9), ("Ears", 3)));
        list.Add(S(CategoryEveryday, "What kind of gift would you get somebody that spends a lot of time at the beach?", false,
            ("Towel", 45), ("Bathing Suit", 17), ("Sun Screen", 10), ("Umbrella", 10), ("Sunglasses", 8), ("Beach Chair", 7)));
        list.Add(S(CategoryEveryday, "Name something the doctor begins to check as you get older.", false,
            ("Heart", 34), ("Prostate", 28), ("Blood Pressure", 18), ("Colon", 5), ("Vision", 4), ("Hearing", 4), ("Cholesterol", 3)));
        list.Add(S(CategoryKids, "Name something you'd find in a school lost-and-found box.", false,
            ("Jacket", 33), ("Hat", 22), ("Gloves", 16), ("Lunch Box", 7), ("Glasses", 7), ("Book", 6), ("Shoes", 5)));
        list.Add(S(CategoryKids, "Name a good gift for a high school graduate.", false,
            ("Car", 34), ("Money", 34), ("Luggage", 4), ("Dictionary", 4), ("Date Book", 3), ("Back Pack", 2), ("A Trip", 2)));
        list.Add(S(CategoryKids, "Name something you see at a WWE match you'd never see at a high school wrestling match.", false,
            ("Blood", 26), ("Violence", 26), ("Characters", 12), ("Costumes", 12), ("Throwing Chairs", 9)));
        list.Add(S(CategoryKids, "Name something a college student might hide before his parents came to visit.", false,
            ("Beer", 46), ("Dirty Clothes", 28), ("Grades", 9), ("Sweetheart", 5), ("Cigarettes", 4), ("Dirty Dishes", 4)));
        list.Add(S(CategoryWork, "Name something a magician might make disappear.", false,
            ("Rabbit", 43), ("Assistant/Spectator", 36), ("Bird", 7), ("Money", 4), ("Flowers", 3), ("Her/Himself", 3)));
        list.Add(S(CategoryWork, "Why might someone's phone number be unlisted?", false,
            ("Privacy", 35), ("Famous", 17), ("Avoid Telemarketers", 12), ("Occupation", 11), ("Getting Prank Calls", 10), ("Just Moved", 5), ("Bill Collectors", 5)));
        list.Add(S(CategoryWork, "On a scale from 1-10, how happy do you hope your ex is with their life?", false,
            ("5", 27), ("1", 23), ("10", 15), ("8", 13), ("7", 8), ("3", 4), ("2", 4)));
        list.Add(S(CategoryPopCulture, "Name a child star who's still famous today.", false,
            ("Drew Barrymore", 27), ("Michael Jackson", 20), ("Olsen Twins", 16), ("Jodie Foster", 13), ("Ron Howard", 10), ("Brooke Shields", 8)));
        list.Add(S(CategoryPopCulture, "When you've had a bad day, name something you're told to do to make you feel better.", false,
            ("Lay down", 46), ("Drink", 21), ("Smile", 14), ("Eat", 11), ("Cry", 4), ("Talk About It", 3)));
        list.Add(S(CategoryPopCulture, "How many days does a cold last?", false,
            ("7", 36), ("3", 25), ("5", 17), ("4", 10), ("6", 6)));
        list.Add(S(CategoryPopCulture, "What occupation might someone have if they carry a folder marked \"top secret\"?", false,
            ("Private Investigator", 28), ("Police Officer", 25), ("Lawyer", 17), ("Politician", 12), ("Soldier", 8), ("IRS", 3), ("Doctor", 3)));
        list.Add(S(CategoryPopCulture, "What are some things that people send by email that they used to send through the mail?", false,
            ("Letter", 37), ("Pictures", 23), ("Cards", 16), ("Invitations", 10), ("Bills", 8)));
        list.Add(S(CategoryPopCulture, "If a woman was to marry Tarzan, name something she would have to get used to.", false,
            ("Living In Jungle", 38), ("His Yelling", 17), ("His Swinging", 17), ("Apes", 13), ("His Outfit", 9), ("His Odor", 5)));
        return list;
    }

    public static List<FeudSurvey> BuildSuddenDeathSurveys()
    {
        return
        [
            // 35 General Single-Answer Sudden Death Tie-Breakers (Top #1 Answer Only!)
            SD("Top Answer Only: Name the one thing people grab first if their house alarm goes off.", "Phone", 64),
            SD("Top Answer Only: Name the most popular topping on a cheeseburger besides cheese.", "Bacon", 58),
            SD("Top Answer Only: Name the animal most people are terrified of running into in the ocean.", "Shark", 78),
            SD("Top Answer Only: Name the first drink most adults reach for every morning.", "Coffee", 74),
            SD("Top Answer Only: Name the holiday where Americans spend the most money on gifts.", "Christmas", 88),
            SD("Top Answer Only: Name the item people forget most often at the grocery store.", "Milk", 52),
            SD("Top Answer Only: Name the sport most Americans watch on Sunday afternoons in the fall.", "Football (NFL)", 86),
            SD("Top Answer Only: Name the room in the house people remodel most often.", "Kitchen", 62),
            SD("Top Answer Only: Name the planet known for its giant rings.", "Saturn", 89),
            SD("Top Answer Only: Name the #1 excuse people give a police officer for speeding.", "Running Late", 61),
            SD("Top Answer Only: Name the condiment Americans put on almost everything.", "Ketchup", 67),
            SD("Top Answer Only: Name the bird associated with Thanksgiving.", "Turkey", 96),
            SD("Top Answer Only: Name the superhero known as the 'Dark Knight'.", "Batman", 94),
            SD("Top Answer Only: Name the fruit used to make guacamole.", "Avocado", 95),
            SD("Top Answer Only: Name the city famous for Broadway shows and Times Square.", "New York City", 93),
            SD("Top Answer Only: Name the board game where players buy Boardwalk and Park Place.", "Monopoly", 94),
            SD("Top Answer Only: Name the #1 thing couples argue about most.", "Money", 66),
            SD("Top Answer Only: Name the fast-food side order almost everyone eats in the car before getting home.", "French Fries", 84),
            SD("Top Answer Only: Name the color of a traditional school bus.", "Yellow", 95),
            SD("Top Answer Only: Name the musical instrument most rock stars smash on stage.", "Guitar", 88),
            SD("Top Answer Only: Name the dog breed famous for black-and-white spots.", "Dalmatian", 92),
            SD("Top Answer Only: Name the #1 thing people check on their phone right before going to sleep.", "Alarm Clock", 56),
            SD("Top Answer Only: Name the US state famous for Hollywood.", "California", 94),
            SD("Top Answer Only: Name the classic snack people buy at a movie theater.", "Popcorn", 89),
            SD("Top Answer Only: Name the piece of jewelry exchanged at a wedding.", "Ring", 96),
            SD("Top Answer Only: Name the #1 thing people complain about at the beach.", "Sand Everywhere", 63),
            SD("Top Answer Only: Name the wizard with a lightning-bolt scar.", "Harry Potter", 95),
            SD("Top Answer Only: Name the card game where you shout '21' or 'Hit Me'.", "Blackjack", 91),
            SD("Top Answer Only: Name the #1 chore teenagers hate doing.", "Cleaning Their Room", 65),
            SD("Top Answer Only: Name the drink people toast with at midnight on New Year's Eve.", "Champagne", 90),
            SD("Top Answer Only: Name the insect people hate buzzing around a summer picnic.", "Mosquito / Fly", 68),
            SD("Top Answer Only: Name the appliance in the kitchen that runs 24 hours a day.", "Refrigerator", 92),
            SD("Top Answer Only: Name the #1 flower given on Valentine's Day.", "Red Rose", 91),
            SD("Top Answer Only: Name the piece of furniture everyone fights over in the living room.", "Recliner / Couch", 72),
            SD("Top Answer Only: Name the classic karaoke anthem that starts with 'Just a small town girl...'.", "Don't Stop Believin'", 91),

            // 10 Adults Only (18+ / Cheeky) Single-Answer Sudden Death Tie-Breakers
            SD("Top Answer Only (18+): Name the #1 shot that makes people regret their life choices the next morning.", "Tequila", 74, isAdult: true),
            SD("Top Answer Only (18+): Name the first piece of clothing women rip off the second they get home.", "Bra", 82, isAdult: true),
            SD("Top Answer Only (18+): Name the #1 thing someone definitely does NOT want to hear murmured in bed.", "Someone Else's Name", 85, isAdult: true),
            SD("Top Answer Only (18+): Name the emoji most commonly used as a suggestive double-entendre in texts.", "Eggplant (🍆)", 79, isAdult: true),
            SD("Top Answer Only (18+): Name the #1 promise every hungover person makes on Sunday morning.", "'I'm Never Drinking Again'", 83, isAdult: true),
            SD("Top Answer Only (18+): Name the browser mode people open when they don't want their search history saved.", "Incognito / Private Mode", 88, isAdult: true),
            SD("Top Answer Only (18+): Name the #1 person drunk bar patrons text at 2:00 AM.", "Their Ex", 77, isAdult: true),
            SD("Top Answer Only (18+): Name the city famous for the slogan 'What Happens Here, Stays Here'.", "Las Vegas", 94, isAdult: true),
            SD("Top Answer Only (18+): Name the #1 place couples fool around besides a bedroom.", "Backseat of a Car", 68, isAdult: true),
            SD("Top Answer Only (18+): Name the #1 thing people lie about on their dating app profile.", "Age / Height", 71, isAdult: true)
        ];
    }
}
