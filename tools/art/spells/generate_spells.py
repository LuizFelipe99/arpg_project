import sys

import fire
import ice
import mystic
import steel
import storm

FAMILIES = {"fire": fire, "ice": ice, "storm": storm, "mystic": mystic, "steel": steel}

if __name__ == "__main__":
    for family_name in sys.argv[1:] or FAMILIES:
        FAMILIES[family_name].create_all()
        print(family_name)
