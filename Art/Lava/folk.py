"""The kids, out of the living room (../Den/people.py), in the poses of poses.json: Stance.Run.cs gives those."""
import base
base.PLAN, work, base.WORK = base.den.PLAN, base.WORK, base.HERE  # kid.py wants the living room's own plan; the poses are next to this
import people
del base.PLAN
base.WORK = people.WORK = work
from people import guest, show, LOOKS, POSES
