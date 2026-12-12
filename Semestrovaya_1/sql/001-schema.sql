CREATE TABLE IF NOT EXISTS articles(id serial PRIMARY KEY,title varchar(120) NOT NULL,slug varchar(80) NOT NULL UNIQUE,body text NOT NULL,category varchar(50) NOT NULL,published boolean NOT NULL DEFAULT false);
CREATE TABLE IF NOT EXISTS resources(id serial PRIMARY KEY,name varchar(60) NOT NULL,terrain varchar(60) NOT NULL,description text NOT NULL,icon varchar(20) NOT NULL);
CREATE TABLE IF NOT EXISTS rooms(id serial PRIMARY KEY,name varchar(80) NOT NULL,host varchar(40) NOT NULL,description text NOT NULL,capacity integer NOT NULL CHECK(capacity BETWEEN 3 AND 6),status varchar(40) NOT NULL);
CREATE TABLE IF NOT EXISTS users(id serial PRIMARY KEY,login varchar(40) NOT NULL UNIQUE,passwordhash text NOT NULL,role varchar(20) NOT NULL CHECK(role IN ('admin')));
