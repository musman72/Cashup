USE CashupNewDB;
GO

IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Admins')
    PRINT 'Admins table EXISTS'
ELSE
    PRINT 'Admins table DOES NOT EXIST'


SELECT name AS TableName, create_date 
FROM sys.tables 
ORDER BY name;
