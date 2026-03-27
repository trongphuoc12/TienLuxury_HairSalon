using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Bson.Serialization;
using System.Linq;

namespace TienLuxury.Helpers
{
    public static class DbSeeder
    {
        public static async Task SeedData(IMongoDatabase database)
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "DataSeeding.json");
            
            if (!File.Exists(filePath)) return;

            var jsonData = await File.ReadAllTextAsync(filePath);
            var rootBson = BsonSerializer.Deserialize<BsonDocument>(jsonData);

            await SeedCollection(database, "category", rootBson);

            var categoryCol = database.GetCollection<BsonDocument>("category");
            var allCategories = await categoryCol.Find(new BsonDocument()).ToListAsync();

            string[] otherCollections = { "service", "product", "employee", "voucher", "invoice", "reservation" };

            foreach (var colName in otherCollections)
            {
                var collection = database.GetCollection<BsonDocument>(colName);
                
                if (await collection.CountDocumentsAsync(new BsonDocument()) == 0)
                {
                    if (rootBson.Contains(colName) && rootBson[colName].IsBsonArray)
                    {
                        var documents = rootBson[colName].AsBsonArray.Select(x => x.AsBsonDocument).ToList();
                        
                        foreach (var doc in documents)
                        {
                            if (doc.Contains("CategoryName"))
                            {
                                var catName = doc["CategoryName"].AsString;
                                var matchedCat = allCategories.FirstOrDefault(c => c["CategoryName"].AsString == catName);
                                if (matchedCat != null)
                                {
                                    doc["CategoryId"] = matchedCat["_id"]; 
                                }
                            }

                            if (colName == "product" && !doc.Contains("IsSold"))
                            {
                                doc["IsSold"] = false;
                            }
                        }

                        if (documents.Any())
                        {
                            await collection.InsertManyAsync(documents);
                            Console.WriteLine($">>> [DONE] Da đổ dữ liệu cho bảng: {colName}");
                        }
                    }
                }
            }
        }

        private static async Task SeedCollection(IMongoDatabase database, string colName, BsonDocument rootBson)
        {
            var collection = database.GetCollection<BsonDocument>(colName);
            if (await collection.CountDocumentsAsync(new BsonDocument()) == 0)
            {
                if (rootBson.Contains(colName) && rootBson[colName].IsBsonArray)
                {
                    var docs = rootBson[colName].AsBsonArray.Select(x => x.AsBsonDocument).ToList();
                    if (docs.Any()) await collection.InsertManyAsync(docs);
                }
            }
        }
    }
}