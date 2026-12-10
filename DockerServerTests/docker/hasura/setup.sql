create table books(id serial primary key, title text not null, author text);
insert into books(title,author) values ('Dune','Herbert'),('Emma','Austen');
