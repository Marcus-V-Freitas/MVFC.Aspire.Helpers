// Creates the replica set or adjusts an existing one to the requested member count, preserving member 0 data.
const members = Number(process.env.MVFC_MONGO_MEMBERS);
const basePort = Number(process.env.MVFC_MONGO_BASE_PORT);
// A single member keeps the address used by the default initialization script.
const hostOf = id => `${members === 1 ? "localhost" : "127.0.0.1"}:${basePort + id}`;
const memberOf = id => ({ _id: id, host: hostOf(id), priority: id === 0 ? 2 : 1 });
const electionTimeoutMillis = 2000;

function waitUntil(description, condition) {
    const deadline = Date.now() + 60000;
    let lastError = "";
    while (Date.now() < deadline) {
        try {
            if (condition()) return;
        } catch (e) {
            lastError = e.message;
        }
        sleep(100);
    }
    throw new Error(`Timed out waiting for ${description}. ${lastError}`);
}

waitUntil("member 0", () => {
    db = connect(`mongodb://127.0.0.1:${basePort}/admin?directConnection=true&serverSelectionTimeoutMS=2000`);
    return db.runCommand({ ping: 1 }).ok;
});

const waitForPrimary = () => waitUntil("member 0 to become primary", () => db.hello().isWritablePrimary);

let config = null;
try {
    config = rs.conf();
} catch (e) {
    if (e.codeName !== "NotYetInitialized") throw e;
}

if (config === null) {
    rs.initiate({
        _id: "rs0",
        settings: { electionTimeoutMillis },
        members: Array.from({ length: members }, (_, id) => memberOf(id)),
    });
} else if (config.members.some(m => m.host !== hostOf(m._id))) {
    // The stored addresses came from other ports, so no primary can be elected until they are replaced.
    config.members.forEach(m => { m.host = hostOf(m._id); });
    config.version++;
    rs.reconfig(config, { force: true });
}
waitForPrimary();

// Voting members change one at a time, as MongoDB requires.
rs.conf().members.filter(m => m._id >= members).reverse().forEach(m => {
    rs.remove(m.host);
    waitForPrimary();
});

for (let id = 0; id < members; id++) {
    if (rs.conf().members.some(m => m._id === id)) continue;
    rs.add(memberOf(id));
    waitUntil(`member ${id} to synchronize`, () =>
        rs.status().members.find(m => m._id === id).stateStr === "SECONDARY");
}

config = rs.conf();
if (config.settings.electionTimeoutMillis !== electionTimeoutMillis || config.members[0].priority !== 2) {
    config.settings.electionTimeoutMillis = electionTimeoutMillis;
    config.members[0].priority = 2;
    config.version++;
    rs.reconfig(config);
    waitForPrimary();
}

print(`Replica set ready with ${rs.conf().members.length} member(s).`);
