"""The game's own workbench (Art/Taken), for the figures here."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); TAKEN = os.path.join(HERE, '..', '..', 'Art', 'Taken')
os.environ.setdefault('TAKEN_WORK', os.path.join(HERE, 'work'))
sys.path.insert(0, TAKEN); sys.dont_write_bytecode = True
from clothes import *
import people
from people import light
