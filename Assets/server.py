import asyncio
import websockets
import json
import random
import websockets.exceptions

BOARD_WIDTH = 8

VOID = 0
SCOUT_RED = 1
SCOUT_BLUE = 2
SCOUT_GREEN = 3
PICKUP = 4

class Walker:
    def __init__(self, unit_id, scout_type, spawn_location):
        self.unit_id = unit_id
        self.scout_type = scout_type
        self.pos_x, self.pos_y = spawn_location
        self.heading = random.randint(0, 3)
        self.collected_items = 0

    def traverse(self, board, pickups_list):

        moves = [(0, -1), (0, 1), (-1, 0), (1, 0)]
        dx, dy = moves[self.heading]
        
        next_x, next_y = self.pos_x + dx, self.pos_y + dy
        
       
        if not (0 <= next_x < BOARD_WIDTH and 0 <= next_y < BOARD_WIDTH):
            self.heading = (self.heading + 1) % 4
            return
        

        if (next_x, next_y) in pickups_list:
            self.collected_items += 1
            pickups_list.remove((next_x, next_y))
        

        if random.random() < 0.2:
            self.heading = random.randint(0, 3)
        
        self.pos_x, self.pos_y = next_x, next_y
        board[self.pos_y][self.pos_x] = self.scout_type


async def game_loop(websocket_conn):
    board = [[VOID for _ in range(BOARD_WIDTH)] for _ in range(BOARD_WIDTH)]
    loot = [(1, 1), (6, 1), (1, 6), (6, 6), (3, 3), (4, 4), (2, 5), (5, 2)]

    walker_1 = Walker(unit_id=1, scout_type=SCOUT_RED, spawn_location=(0, 0))
    walker_2 = Walker(unit_id=2, scout_type=SCOUT_BLUE, spawn_location=(BOARD_WIDTH - 1, 0))
    walker_3 = Walker(unit_id=3, scout_type=SCOUT_GREEN, spawn_location=(BOARD_WIDTH - 1, BOARD_WIDTH - 1))

    board[walker_1.pos_y][walker_1.pos_x] = SCOUT_RED
    board[walker_2.pos_y][walker_2.pos_x] = SCOUT_BLUE
    board[walker_3.pos_y][walker_3.pos_x] = SCOUT_GREEN

    for x, y in loot:
        board[y][x] = PICKUP

 
    try:
        iteration = 0
        while True:
 
            board = [[VOID for _ in range(BOARD_WIDTH)] for _ in range(BOARD_WIDTH)]
            

            for x, y in loot:
                board[y][x] = PICKUP
            

            walker_1.traverse(board, loot)
            walker_2.traverse(board, loot)
            walker_3.traverse(board, loot)
            

            board[walker_1.pos_y][walker_1.pos_x] = SCOUT_RED
            board[walker_2.pos_y][walker_2.pos_x] = SCOUT_BLUE
            board[walker_3.pos_y][walker_3.pos_x] = SCOUT_GREEN

            flat_board = [board[y][x] for x in range(BOARD_WIDTH) for y in range(BOARD_WIDTH)]

            payload = {
                "board": flat_board,
                "walkers": [
                    {"id": walker_1.unit_id, "type": walker_1.scout_type, "x": walker_1.pos_x, "y": walker_1.pos_y, "collected": walker_1.collected_items},
                    {"id": walker_2.unit_id, "type": walker_2.scout_type, "x": walker_2.pos_x, "y": walker_2.pos_y, "collected": walker_2.collected_items},
                    {"id": walker_3.unit_id, "type": walker_3.scout_type, "x": walker_3.pos_x, "y": walker_3.pos_y, "collected": walker_3.collected_items},
                ],
                "cycle": iteration
            }

            message = json.dumps(payload)
            await websocket_conn.send(message)
            print(f"Cycle {iteration}: Walker 1 collected {walker_1.collected_items} items, Walker 2 collected {walker_2.collected_items} items, Walker 3 collected {walker_3.collected_items} items")

            await asyncio.sleep(0.6)
            iteration += 1

    except websockets.exceptions.ConnectionClosedError:
        print("Connection terminated")
    except websockets.exceptions.ConnectionClosedOK:
        print("Connection closed normally")


async def connection_handler(ws):
    print("Client connected")
    await game_loop(ws)


async def start_server():
    async with websockets.serve(connection_handler, "localhost", 8765):

        print("Running on ws://localhost:8765")
        await asyncio.Future()


if __name__ == "__main__":
    asyncio.run(start_server())
