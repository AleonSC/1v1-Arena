# Zombie Survival: the intro

**In the game now**, before every match. 43 seconds with sound, with the game's own map, zombies, survivors, rifle and weathered look. Only
the street outside the map is new.

![](pictures/shots.jpg)

| | Part | From | To | What happens |
|---|---|---|---|---|
| 1 | Running | 0.0 | 7.4 | Pitch dark. Two head torches come up a street, running for their lives, and pass the camera on both sides |
| 2 | The horde | 7.4 | 13.7 | The empty street, and a second of silence. Then a horde that fills it fades in out of the dark, eyes first. Street lamps come on over it one by one, and it charges |
| 3 | The chase | 13.7 | 19.9 | Ahead of them, the horde itself, their boots, and then through a hole in a wall |
| 4 | Dead end | 19.9 | 25.6 | They pull up on the map. Their light goes up a wall: NO WAY OUT. From above: four walls and the horde coming in |
| 5 | The look | 25.6 | 30.4 | They look at each other, nod, and turn to face it |
| 6 | Ready | 30.4 | 36.3 | Each cocks a rifle, they take aim, and the horde is on them |
| 7 | The title | 36.3 | 43.0 | Black. ZOMBIE slams onto the screen and bleeds. SURVIVAL is shot into place under it, still glowing |

The film: `Tools/ZombieIntro/film.sh intro.mp4` makes it from the game's own code and shaders. `film.sh intro.mp4 1280 720 24 8` films it in another street.

To change it, in `Assets/Scripts/Scenarios/ZombieSurvival/Film/`:

- `ZombieFilm.cs`: when everything happens (at the top), and every shot with its camera, who is in it and what they do.
- `FilmStreet.cs`: the map with a hole in its wall, and the street. `FilmSurvivor.cs` and `FilmDead.cs`: how the players and the zombies move.
- `FilmTitle.cs`: the letters. `Assets/Resources/ZombieSurvival/Film*.shader`: light, fog and how the title looks.
- `ZombieFilmSound.cs`: everything you hear, all made in code.

`dotnet run -c Release --project Tools/ZombieIntro check` says whether it still hangs together.

Lamps, the police car and the title never flash more than three times a second on purpose: faster can set off seizures.
