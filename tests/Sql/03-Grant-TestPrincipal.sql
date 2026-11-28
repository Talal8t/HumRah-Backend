-- Login SQL Server Security mein securely create karna; password script mein nahi.
IF DB_NAME() <> N'fyp_Humrah_Test'
    THROW 50000, 'Incorrect test principal target.', 1;
IF SUSER_ID(N'humrah_test_user') IS NULL
    THROW 50000, 'Create the restricted SQL login before mapping it.', 1;

IF USER_ID(N'humrah_test_user') IS NULL
    CREATE USER [humrah_test_user] FOR LOGIN [humrah_test_user] WITH DEFAULT_SCHEMA = [dbo];

-- Sirf test schema par application DML; schema owner permissions nahi.
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[dbo] TO [humrah_test_user];
