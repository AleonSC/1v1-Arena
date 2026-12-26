"""Makes everything in Assets/Resources/Getaway but the menu's pictures and the shaders:  python3 export.py [cars things houses city]"""
from bench import *

if __name__ == '__main__':
    kit.clear()
    which = sys.argv[1:] or ['cars', 'things', 'houses', 'city']
    if 'cars' in which:
        import cars
        send('Cars', *cars.cars())
    if 'things' in which:
        import things
        send('Props', things.props()); send('Heli', things.heli())
    if 'houses' in which:
        import houses
        send('Houses', *[houses.house(n) for n in range(6)])
    if 'city' in which:
        import city, light
        parts = city.everything()
        lights = list(city.LIGHTS)
        send('City', *parts)
        light.save(lights)
