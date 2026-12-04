CREATE TABLE Events (
    id INTEGER PRIMARY KEY,
    Name TEXT,
    city TEXT,
    price REAL,
    Capacity INTEGER DEFAULT 5
);

CREATE TABLE Tickets (
    EventId INTEGER,
    BuyerName TEXT
);

INSERT INTO Events (Name, city, price, Capacity) VALUES
    ('rock night', 'cairo', 250, 5),
    ('jazz evening', 'alexandria', 180, 5),
    ('tech talk', 'suez', 100, 5);