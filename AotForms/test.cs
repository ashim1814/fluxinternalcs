using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

class Program {
    static void Main() {
        var body = new { app_name = "enemypull", version = "1.0", username = "test", password = "pwd", hwid = "123" };
        var node = JObject.FromObject(body);
        if (node["app_name"] == null) node["app_name"] = "enemypull";
        if (node["secret"] == null) node["secret"] = "mysecret";
        if (node["owner_id"] == null) node["owner_id"] = "owner";
        Console.WriteLine(node.ToString());
    }
}
