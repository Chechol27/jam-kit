
Singletons are too big of a compromise for accessing globally scoped core systems and either end up as a giant unmaintainable monolith or a hard to document and maintain set of global state objects.

A service locator provides more commodities like modularization and the possibility of swapping implementations via interfaces, but it also creates a couple of points of friction when it comes of coupling and dependency tracking, for example:

* when an object needs a service, it simply pulls it out of the locator with a direct call, making the object coupled to both the locator and (if not using interfaces) with an specific implementation of a service, also adding hidden dependencies.
* when one service requires another (rare), a direct request to the locator could result in dependency cycles that make testing messy.

and why are these issues? we can evaluate this as a 3 threshold problem, all 3 related to coupling:

1. **Testability:** can objects be tested in isolation?
2. **Reusability:** can logic be migrated and reused in other projects?
3. **Dependency visibility:** is the coupling easy to detect?

Interfaces solve **1** and **2** (making mock implementations and shipping editable interfaces respectively), and **Dependency Injection** solves **3**.

a nice middle ground is a hybrid approach (Service Locator + Dependency Injection) coupled with a layered systems culture:

- [[Service Locator]]
- [[Service Dependencies]]
- [[Actor]]
- [[Actor Components]]
- [[Plain Components]]

```mermaid
flowchart TB
	subgraph locator ["Service Locator"]
		direction LR
		subgraph service_list ["Created Services"]
			service_1["Service 1"]
			service_2["Service 2"]
			service_3["Service 3"]
		end
	end
	
	subgraph pulled_services ["Pulled services by actor (Resolved from actor components)"]
		direction LR
		pulled_service_1["Service 1"]
		pulled_service_2["Service 2"]
	end
	
	subgraph actor ["Actor"]
		direction LR
		actor_component_1["Actor Component1"]
		actor_component_2["Actor Component2"]
		actor_component_3["Actor Component3"]
	end
	
	locator --pulled required services--> pulled_services 
	pulled_service_1 --IService1 Injection--> actor_component_1
	pulled_service_1 --IService1 Injection--> actor_component_2
	pulled_service_2 --IService2 Injection--> actor_component_2
	actor_component_1 --Direct Injection--> actor_component_3
```

