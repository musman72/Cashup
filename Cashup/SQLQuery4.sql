-- Use correct database
USE cashupDB;
GO

-- Create Admins table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES 
               WHERE TABLE_NAME = 'Admins')
BEGIN
    CREATE TABLE [dbo].[Admins] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [FullName] NVARCHAR(MAX) NULL,
        [PhoneNumber] NVARCHAR(MAX) NULL,
        [Email] NVARCHAR(MAX) NOT NULL,
        [Password] NVARCHAR(MAX) NOT NULL
    );
    PRINT '✅ Admins table created';
END
ELSE
BEGIN
    PRINT '✅ Admins table already exists';
END

-- Create Users table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES 
               WHERE TABLE_NAME = 'Users')
BEGIN
    CREATE TABLE [dbo].[Users] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [FullName] NVARCHAR(MAX) NOT NULL,
        [PhoneNumber] NVARCHAR(MAX) NOT NULL,
        [Email] NVARCHAR(MAX) NULL,
        [Password] NVARCHAR(MAX) NOT NULL,
        [MPIN] NVARCHAR(MAX) NULL,
        [Balance] DECIMAL(18,2) DEFAULT 0,
        [IsCardActive] BIT DEFAULT 0,
        [IsBlocked] BIT DEFAULT 0
    );
    PRINT '✅ Users table created';
END
ELSE
BEGIN
    PRINT '✅ Users table already exists';
END

-- Check
SELECT * FROM Admins;
SELECT * FROM Users;


USE cashupDB;
GO

-- First INSERT data
INSERT INTO Users 
(FullName, PhoneNumber, Email, Password, MPIN, Balance, IsCardActive, IsBlocked)
VALUES 
('Hassaan Shakeel', '03001234567', 'hassaan@au.edu.pk', 'user123', '1122', 10000.00, 0, 0);

INSERT INTO Admins 
(FullName, PhoneNumber, Email, Password)
VALUES 
('System Admin', '0000000000', '0000', 'admin123');

-- Verify
SELECT * FROM Users;
SELECT * FROM Admins;

USE cashupDB;
GO

-- Simple create without foreign keys
CREATE TABLE [dbo].[Transactions] (
    [Id] INT IDENTITY(1,1) PRIMARY KEY,
    [SenderId] INT NULL,
    [ReceiverId] INT NULL,
    [Amount] DECIMAL(18,2) NOT NULL,
    [Date] DATETIME NOT NULL DEFAULT GETDATE(),
    [TransactionType] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(MAX) NULL
);

-- Insert test data
INSERT INTO Transactions (SenderId, ReceiverId, Amount, TransactionType, Description)
VALUES 
(1, NULL, 1000.00, 'Deposit', 'Initial deposit'),
(NULL, 1, 500.00, 'Withdrawal', 'ATM withdrawal'),
(1, 2, 200.00, 'Transfer', 'Sent to friend');

SELECT * FROM Transactions;

USE cashupDB;
GO

-- Simple create (no foreign key)
CREATE TABLE SystemRequests (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    RequestType VARCHAR(50) NOT NULL,
    Status VARCHAR(20) DEFAULT 'Pending',
    RequestDate DATETIME DEFAULT GETDATE()
);

-- Insert test data
INSERT INTO SystemRequests (UserId, Amount, RequestType, Status)
VALUES 
(1, 10000, 'Loan', 'Pending'),
(1, 5000, 'Deposit', 'Approved'),
(2, 20000, 'Loan', 'Rejected');

-- Check
SELECT * FROM SystemRequests;