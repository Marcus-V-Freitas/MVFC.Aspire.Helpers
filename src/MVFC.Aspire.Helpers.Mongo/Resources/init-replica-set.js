try {
    var result = rs.initiate({
        "_id": "rs0",
        "members": [{
            "_id": 0,
            "host": "localhost:27017"
        }]
    });
    print("Replica set initiated: " + result.ok);
} catch (e) {
    if (e.message.includes("already initialized")) {
        print("Replica set already initialized.");
    } else {
        print("Error initiating replica set: " + e.message);
    }
}

var deadline = Date.now() + 30000;
while (!db.hello().isWritablePrimary && Date.now() < deadline) {
    sleep(100);
}
print("Replica set primary ready: " + db.hello().isWritablePrimary);
