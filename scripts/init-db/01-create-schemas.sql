-- Create schemas for microservices
CREATE USER customer_user IDENTIFIED BY customer_password;
CREATE USER transaction_user IDENTIFIED BY transaction_password;
CREATE USER document_user IDENTIFIED BY document_password;

-- Grant necessary privileges
GRANT CONNECT, RESOURCE TO customer_user;
GRANT CONNECT, RESOURCE TO transaction_user;
GRANT CONNECT, RESOURCE TO document_user;

-- Grant additional privileges for development
GRANT CREATE TABLE TO customer_user;
GRANT CREATE TABLE TO transaction_user;
GRANT CREATE TABLE TO document_user;

GRANT CREATE SEQUENCE TO customer_user;
GRANT CREATE SEQUENCE TO transaction_user;
GRANT CREATE SEQUENCE TO document_user;

GRANT CREATE INDEX TO customer_user;
GRANT CREATE INDEX TO transaction_user;
GRANT CREATE INDEX TO document_user;

-- Grant privileges for materialized views
GRANT CREATE MATERIALIZED VIEW TO customer_user;
GRANT CREATE MATERIALIZED VIEW TO transaction_user;
GRANT CREATE MATERIALIZED VIEW TO document_user;

-- Grant privileges for procedures and functions
GRANT CREATE PROCEDURE TO customer_user;
GRANT CREATE PROCEDURE TO transaction_user;
GRANT CREATE PROCEDURE TO document_user;

GRANT CREATE FUNCTION TO customer_user;
GRANT CREATE FUNCTION TO transaction_user;
GRANT CREATE FUNCTION TO document_user;

-- Grant privileges for triggers
GRANT CREATE TRIGGER TO customer_user;
GRANT CREATE TRIGGER TO transaction_user;
GRANT CREATE TRIGGER TO document_user;

-- Grant privileges for views
GRANT CREATE VIEW TO customer_user;
GRANT CREATE VIEW TO transaction_user;
GRANT CREATE VIEW TO document_user;

-- Grant system privileges for advanced features
GRANT UNLIMITED TABLESPACE TO customer_user;
GRANT UNLIMITED TABLESPACE TO transaction_user;
GRANT UNLIMITED TABLESPACE TO document_user;

-- Grant privileges for advanced Oracle features
GRANT EXECUTE ON DBMS_CRYPTO TO customer_user;
GRANT EXECUTE ON DBMS_CRYPTO TO transaction_user;
GRANT EXECUTE ON DBMS_CRYPTO TO document_user;

-- Grant privileges for partitioning
GRANT CREATE ANY TABLE TO customer_user;
GRANT CREATE ANY TABLE TO transaction_user;
GRANT CREATE ANY TABLE TO document_user;

-- Grant privileges for auditing
GRANT AUDIT SYSTEM TO customer_user;
GRANT AUDIT SYSTEM TO transaction_user;
GRANT AUDIT SYSTEM TO document_user;

COMMIT;
