import zmq.utils
import data.SoundGame
from voogle import Voogle
from model.VGGishEmbedding import VGGishEmbedding
import sys
import zmq
import os
import numpy
import concurrent.futures
import data
from zmq.utils.monitor import recv_monitor_message
sys.path.append("./generated")
from generated import Client_pb2, Server_pb2, RequestTypeEnum_pb2, ResponseTypeEnum_pb2, VoogleGroupEnum_pb2

from typing import List, Dict, Tuple

class Status:
	def __init__(self):
		self.is_running = True

def main(port: int, voogle_path: str, representations_path: str, data_path: str, groups: List[str]) -> int:
	sys.stderr.flush()
	status = Status()
	url = "tcp://localhost:" + str(port)
	context = zmq.Context()
	socket = context.socket(zmq.REP)
	monitor = socket.get_monitor_socket()
	poller = zmq.Poller()
	poller.register(socket, zmq.POLLIN)
	poller.register(monitor, zmq.POLLIN)
	if connect(socket, monitor, url) is True:
		print("Connected", flush=True)
		voogle_server_loop(poller, socket, monitor, url, voogle_path, representations_path, data_path, groups, status)
		error = 0
	else:
		error = 1
	poller.unregister(socket)
	poller.unregister(monitor)
	socket.close()
	return error

def voogle_server_loop(poller: zmq.Poller, socket: zmq.Socket, monitor: zmq.Socket, url: str, voogle_path: str, representations_path: str, data_path: str, groups: List[str], status: Status):
	voogles = start_voogles(voogle_path, representations_path, data_path, groups)
	while status.is_running is True:
		socks = dict(poller.poll(1000))
		if monitor in socks:
			evt = recv_monitor_message(monitor, zmq.NOBLOCK)
			id = evt['event']
			if id == zmq.EVENT_DISCONNECTED:
				print("Disconnected", flush=True)
				status.is_running = False
		if status.is_running is True and socket in socks:
			hdr_bytes = socket.recv(zmq.NOBLOCK)
			hdr = Client_pb2.RequestHeader()
			hdr.ParseFromString(hdr_bytes)
			if hdr.type == RequestTypeEnum_pb2.RequestType.DISCONNECT:
				print("Disconnection command received", flush=True)
				socket.disconnect(url)
				status.is_running = False
			elif hdr.type == RequestTypeEnum_pb2.RequestType.VOICE_QUERY:
				print("Voice query received", flush=True)
				qry_bytes = socket.recv(zmq.NOBLOCK)
				qry = Client_pb2.VoiceQuery()
				qry.ParseFromString(qry_bytes)
				resp_hdr = Server_pb2.ResponseHeader()
				resp_hdr.response = ResponseTypeEnum_pb2.MATCHES
				socket.send_multipart((resp_hdr.SerializeToString(), voogles_search(voogles, {int(spec.group): spec.description for spec in qry.specifications}, numpy.array(qry.data, dtype='float', copy=False), qry.freq, qry.count).SerializeToString()), copy=False)
				print("Matches sent", flush=True)
			elif hdr.type == RequestTypeEnum_pb2.RequestType.UPDATE_VOOGLE:
				print("Update Voogle command received", flush=True)
				update_request = socket.recv(zmq.NOBLOCK)
				voogles[update_request.group] = start_voogle(voogle_path, representations_path, data_path, int(update_request.group))
				resp_hdr = Server_pb2.ResponseHeader()
				resp_hdr.response = ResponseTypeEnum_pb2.UPDATED
				socket.send(resp_hdr.SerializeToString(), copy=False)
				print("Voogle updated", flush=True)
			elif hdr.type == RequestTypeEnum_pb2.PING:
				print("Ping received", flush=True)
				resp_hdr = Server_pb2.ResponseHeader()
				resp_hdr.response = ResponseTypeEnum_pb2.PONG
				socket.send(resp_hdr.SerializeToString(), copy = False)
				print("Pong sent", flush=True)

def start_voogles(voogle_path: str, representations_path: str, data_path: str, groups: List[str]) -> Dict[int, Voogle]:
	voogles = {}
	for group in groups:
		voogle = start_voogle(voogle_path, representations_path, data_path, int(group))
		if voogle:
			voogles[int(group)] = voogle
	return voogles

def start_voogle(voogle_path: str, representations_path: str, data_path: str, group: int):
	try:
		repr_folder = str.lower(VoogleGroupEnum_pb2.VoogleGroup.Name(group))
		os.makedirs(repr_folder, exist_ok=True)
		model = VGGishEmbedding(os.path.join(voogle_path, 'model/weights/vggish_pretrained_convs.pth'))
		dataset = data.SoundGame.SoundGame(os.path.join(data_path, repr_folder), representations_path, model)
		voogle = Voogle(model, dataset, False)
	except FileNotFoundError:
		voogle = None
	return voogle

def voogles_search(voogles: Dict[int, Voogle], descriptions: Dict[int, str], data: numpy.ndarray, freq: int, count: int):
	matches = Server_pb2.Matches()
	if len(voogles) > 0:
		with concurrent.futures.ThreadPoolExecutor(len(voogles)) as executor:
			future_to_matches = {executor.submit(voogle_search, voogles[group], description, data, freq, count): group for group, description in descriptions.items() if group in voogles}
			for future in concurrent.futures.as_completed(future_to_matches):
				m = future.result()
				groupMatches = Server_pb2.GroupMatches()
				groupMatches.group = future_to_matches[future]
				groupMatches.names.extend(m[0])
				groupMatches.scores.extend(m[1])
				matches.matches.append(groupMatches)
	return matches

def voogle_search(voogle: Voogle, description: str, data: numpy.ndarray, freq: int, count: int) -> Tuple[List[str], List[float]]:
	voogle.matches = count
	voogle.require_text_match = description != ""
	match_list, _, _, scores = voogle.search(data, freq, description)
	return (match_list, scores)

def connect(socket: zmq.Socket, monitor: zmq.Socket, url: str) -> bool:
	print("Trying to connect to " + url, flush=True)
	socket.connect(url)
	return wait_for_event(monitor, zmq.EVENT_CONNECTED)

def wait_for_event(monitor: zmq.Socket, exp_id: int) -> bool:
	attempts = 3
	result = False
	time_to_wait: int = 10000
	while result is False and attempts > 0:
		if monitor.poll(time_to_wait) != 0:
			mon_evt = recv_monitor_message(monitor)
			id = mon_evt['event']
			if id == exp_id:
				result = True
		time_to_wait /= 2
	return result

if __name__ == '__main__':
	sys.exit(main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5:]))