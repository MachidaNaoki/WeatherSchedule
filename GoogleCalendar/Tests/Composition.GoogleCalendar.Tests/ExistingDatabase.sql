-- DbContextを分ける前のアプリ(InitialCreateだけを適用)が作ったDBを書き出したもの。中身はダミー
-- 利用者の手元にあるDBの形を表すため、アプリのテーブル定義を変えても、このファイルは変えない

CREATE TABLE "__EFMigrationsLock" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
    "Timestamp" TEXT NOT NULL
);

CREATE TABLE "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

CREATE TABLE "AuthTokens" (
    "Key" TEXT NOT NULL CONSTRAINT "PK_AuthTokens" PRIMARY KEY,
    "Value" TEXT NOT NULL
);

CREATE TABLE "LocationMasters" (
    "Name" TEXT NOT NULL CONSTRAINT "PK_LocationMasters" PRIMARY KEY,
    "Latitude" TEXT NOT NULL,
    "Longitude" TEXT NOT NULL,
    "Version" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);

CREATE TABLE "OpenMeteoWeatherCache" (
    "Latitude" TEXT NOT NULL,
    "Longitude" TEXT NOT NULL,
    "Date" TEXT NOT NULL,
    "WeatherCode" INTEGER NOT NULL,
    "FetchedAt" TEXT NOT NULL,
    "IsPermanent" INTEGER NOT NULL,
    CONSTRAINT "PK_OpenMeteoWeatherCache" PRIMARY KEY ("Latitude", "Longitude", "Date")
);

INSERT INTO "__EFMigrationsHistory" VALUES ('20270101041305_InitialCreate', '11.0.1');
INSERT INTO "AuthTokens" VALUES ('user', 'dummy-encrypted-token');
INSERT INTO "LocationMasters" VALUES ('高尾山', '35.625', '139.243', 2, '2026-12-13 01:00:00', '2026-12-13 01:00:00');
INSERT INTO "OpenMeteoWeatherCache" VALUES ('35.625', '139.243', '2026-12-19', 61, '2026-12-18 01:00:00', 1);
