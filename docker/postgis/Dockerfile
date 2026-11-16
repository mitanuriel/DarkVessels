FROM postgis/postgis:17-3.6

COPY init-identity-database.sql /docker-entrypoint-initdb.d/20-identity-database.sql

USER postgres
