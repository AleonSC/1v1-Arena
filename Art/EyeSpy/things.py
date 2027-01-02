"""What there is to find (nothing that looks like something in island.py): what the list calls it, the model in Model-Storage, and how big it is made (1 is usual)."""
THINGS = [(n.strip(), m, float(k[0]) if k else 1.0, float(k[1]) if len(k) > 1 else 0.0) for n, m, *k in (l.split('|') for l in '''
Rubber duck|bird_rubber_duck
Penguin|bird_penguin
Flamingo|bird_flamingo|1.2
Owl|bird_owl
Toucan|bird_toucan
Frog|critter_frog
Hedgehog|critter_hedgehog
Turtle|critter_turtle
Pig|farm_pig
Elephant|safari_elephant|1.1
Giraffe|safari_giraffe|1.3
Lion|safari_lion
Panda|wild_panda
Fox|wild_fox|1.1
Octopus|sea_octopus
Crab|sea_crab
Shark|sea_shark|1.15
Seahorse|sea_seahorse
Snail|bug_snail
Ladybug|bug_ladybug
T. rex|dino_trex|1.2
Unicorn|horse_unicorn|1.1
Cat|cat_orange
Bananas|fruit_bananas
Pineapple|fruit_pineapple
Watermelon|fruit_watermelon_slice
Strawberry|fruit_strawberry
Cherries|fruit_cherries
Burger|meal_burger
Hot dog|meal_hotdog
Taco|meal_taco
Ice cream|sweet_ice_cream_cone
Donut|sweet_donut_pink|1|70
Cupcake|sweet_cupcake
Lollipop|sweet_lollipop
Pretzel|sweet_pretzel|1|75
Fried egg|protein_egg_fried|1|60
Cheese|protein_cheese
Carrot|veg_carrot
Teapot|drink_teapot
Guitar|strung_guitar_strat_red|1.2
Accordion|keys_accordion
Trumpet|wind_trumpet
Drum|toy_drum
Microphone|stage_mic
Harp|strung_harp
Piano|keys_grand_piano|1.1
Disco ball|stage_disco_ball
Chess knight|chess_knight_black
Dice|dice_d6|0.85
Crown|crown_king|0.95
Key|key_gold
Robot|toy_robot
Rocket|toy_rocket
Teddy bear|decor_teddy
Scissors|desk_item_scissors|1.1|75
Pencil|desk_item_pencil|1.35|68
Telephone|device_telephone
Camera|device_camera
Alarm clock|device_clock_alarm
Typewriter|device_typewriter
Toaster|kitchen_toaster
Light bulb|lamp_bulb
Jester hat|hat_jester
Cowboy hat|hat_cowboy
Viking helmet|hat_viking
Wizard hat|hat_wizard
Roller skate|shoe_roller_skate
Rubber boot|shoe_boot_rain
Boxing glove|hand_boxing
Soccer ball|ball_sport_soccer|0.9
Basketball|ball_sport_basketball|0.9
Bowling pin|stadium_bowling_pin
Trophy|sportwear_trophy_cup
Skateboard|sportwear_skateboard|1.1
Tennis racket|gear_sport_tennis_racket|1.15
Hourglass|toy_hourglass
Kite|toy_kite|1.2
Snow globe|toy_snow_globe
Jack-in-the-box|toy_jack_box
Anchor|pirate_anchor
Treasure map|treasure_map|1|60
Treasure chest|treasure_chest_closed
Message in a bottle|treasure_bottle_message|1.1
Horseshoe|western_horseshoe
Cactus|decor_cactus_pot
Hammer|tool_claw_hammer|1.15
Saw|tool_handsaw|1.15
Plunger|tool_plunger|1.15
Paintbrush|tool_paint_brush|1.15
Watering can|farm_tool_watering_can
Toilet|bath_toilet
Bathtub|bath_bathtub_claw
Magnet|lab_magnet
Telescope|pirate_telescope|1.1
Globe|decor_globe
Traffic cone|construction_cone
Present|christmas_gift_red|0.9
Skull|bones_skull|0.95
Jack-o'-lantern|horror_jack_classic|0.95
Ghost|ghost_cute
Nutcracker|christmas_nutcracker|1.15
Gingerbread man|christmas_gingerbread_man
Balloon dog|circus_balloon_dog
Flying saucer|aircraft_ufo|1.05
Submarine|boat_submarine_yellow|1.15
Garden gnome|farm_tool_gnome
Microscope|lab_microscope
Bicycle|bicycle_kids|1.15
Television|device_tv_retro
Unicycle|circus_unicycle|1.1
Lava lamp|lamp_lava
Lucky cat|asian_maneki_neko
Gumball machine|sweet_gumball_machine|1.1
Pinata|party_pinata|1.2
Heart|pickup_heart|0.9
'''.strip().split('\n'))]
WITHOUT = {'party_pinata': (35,)}  # colours to leave out: the rope it hangs from
BIGGER = {'horse_unicorn': ((67, (0, 1.94, 1.05), 2.4),)}  # parts too small to see: the horn
